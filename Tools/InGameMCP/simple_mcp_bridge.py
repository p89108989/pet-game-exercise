#!/usr/bin/env python3
"""
Unity In-Game MCP Bridge

在 stdin/stdout 上跟 MCP client（Claude Code / Cursor）講 JSON-RPC，
再把工具呼叫轉成 WebSocket 訊息送進 Play 模式下的 Unity（PetMCPServer.cs）。
"""

import asyncio
import websockets
import json
import sys
import os
import logging

log_file = os.path.join(os.path.dirname(__file__), "unity_mcp_debug.log")
logging.basicConfig(
    level=logging.DEBUG,
    format='%(asctime)s [%(levelname)s] %(message)s',
    handlers=[
        logging.FileHandler(log_file, encoding='utf-8'),
        logging.StreamHandler(sys.stderr)
    ]
)

logger = logging.getLogger(__name__)

UNITY_HOST = os.getenv("UNITY_HOST", "localhost")
UNITY_PORT = os.getenv("UNITY_PORT", "8765")
UNITY_URI = f"ws://{UNITY_HOST}:{UNITY_PORT}"

ws_connection = None


def log(message):
    logger.info(message)


async def connect_to_unity():
    """連接到 Unity（PetMCPServer）的 WebSocket 伺服器，失敗會重試數次"""
    global ws_connection

    log(f"Attempting to connect to Unity at {UNITY_URI}")

    max_retries = 5
    retry_delay = 2

    for attempt in range(max_retries):
        try:
            ws_connection = await asyncio.wait_for(
                websockets.connect(UNITY_URI),
                timeout=5.0
            )
            log(f"Connected to Unity at {UNITY_URI}")
            return True
        except asyncio.TimeoutError:
            log(f"Connection timeout (attempt {attempt + 1}/{max_retries})")
        except ConnectionRefusedError:
            log(f"Connection refused - Is Unity in Play mode? (attempt {attempt + 1}/{max_retries})")
        except Exception as e:
            log(f"Connection error: {type(e).__name__} - {e} (attempt {attempt + 1}/{max_retries})")

        if attempt < max_retries - 1:
            log(f"Retrying in {retry_delay} seconds...")
            await asyncio.sleep(retry_delay)

    log("Failed to connect to Unity after all retries")
    log("Please ensure:")
    log("  1. Unity is open and in Play mode")
    log("  2. PetMCPServer is attached to a GameObject in the scene")
    log(f"  3. Port {UNITY_PORT} is not blocked by firewall")
    return False


async def send_unity_request(method, **kwargs):
    """發送請求到 Unity，並回傳解析後的 JSON 結果"""
    global ws_connection

    if ws_connection is None:
        log("WebSocket not connected, attempting to connect...")
        if not await connect_to_unity():
            return {"error": "Not connected to Unity. Is the game running?"}

    try:
        request = {"method": method, **kwargs}
        log(f"Sending to Unity: {json.dumps(request)}")

        await ws_connection.send(json.dumps(request))
        response = await asyncio.wait_for(ws_connection.recv(), timeout=5.0)

        log(f"Received from Unity: {response}")
        return json.loads(response)

    except asyncio.TimeoutError:
        log("Unity request timeout")
        return {"error": "Unity request timeout"}
    except websockets.exceptions.ConnectionClosed as e:
        log(f"Connection to Unity lost: {e}")
        ws_connection = None
        return {"error": "Connection to Unity lost"}
    except Exception as e:
        log(f"Error sending request: {type(e).__name__} - {e}")
        return {"error": str(e)}


async def handle_mcp_request(method, params=None):
    """處理來自 MCP client 的請求"""
    log(f"Handling MCP request: {method} with params: {params}")

    if params is None:
        params = {}

    if method == "initialize":
        return {
            "protocolVersion": "2024-11-05",
            "capabilities": {"tools": {}},
            "serverInfo": {"name": "unity-pet-mcp", "version": "1.0.0"}
        }

    elif method == "notifications/initialized":
        return None

    elif method == "tools/list":
        return {
            "tools": [
                {
                    "name": "get_pet_position",
                    "description": "獲取寵物在遊戲中的當前位置座標",
                    "inputSchema": {"type": "object", "properties": {}, "required": []}
                },
                {
                    "name": "move_pet",
                    "description": "將寵物移動到指定的座標位置",
                    "inputSchema": {
                        "type": "object",
                        "properties": {
                            "x": {"type": "number", "description": "X 座標"},
                            "y": {"type": "number", "description": "Y 座標"},
                            "z": {"type": "number", "description": "Z 座標"}
                        },
                        "required": ["x", "y", "z"]
                    }
                }
            ]
        }

    elif method == "tools/call":
        tool_name = params.get("name")
        arguments = params.get("arguments", {})

        log(f"Calling tool: {tool_name} with arguments: {arguments}")

        if tool_name == "get_pet_position":
            result = await send_unity_request("get_position")
            if "error" in result:
                return {"error": result["error"]}
            return {
                "content": [{
                    "type": "text",
                    "text": f"寵物當前位置：\nX: {result.get('x', 0):.2f}\nY: {result.get('y', 0):.2f}\nZ: {result.get('z', 0):.2f}"
                }]
            }

        elif tool_name == "move_pet":
            x = arguments.get("x")
            y = arguments.get("y")
            z = arguments.get("z")

            if x is None or y is None or z is None:
                return {"error": "Missing required parameters: x, y, z"}

            result = await send_unity_request("move_player", x=x, y=y, z=z)
            if "error" in result:
                return {"error": result["error"]}

            return {
                "content": [{
                    "type": "text",
                    "text": f"寵物已移動到：\nX: {result.get('x', 0):.2f}\nY: {result.get('y', 0):.2f}\nZ: {result.get('z', 0):.2f}"
                }]
            }

        else:
            return {"error": f"Unknown tool: {tool_name}"}

    else:
        return {"error": f"Unknown method: {method}"}


async def main():
    log("=" * 60)
    log("Unity Pet MCP Bridge Starting")
    log(f"Target Unity Server: {UNITY_URI}")
    log(f"Log file: {log_file}")
    log("=" * 60)

    if not await connect_to_unity():
        log("CRITICAL: Cannot connect to Unity. Bridge will still start but may not work.")

    log("Entering main loop, waiting for MCP requests...")

    while True:
        try:
            line = await asyncio.get_event_loop().run_in_executor(None, sys.stdin.readline)

            if not line:
                log("EOF received, exiting")
                break

            line = line.strip()
            if not line:
                continue

            log(f"Received MCP request: {line}")

            try:
                request = json.loads(line)
            except json.JSONDecodeError as e:
                log(f"JSON parse error: {e}")
                continue

            request_id = request.get("id")
            method = request.get("method")
            params = request.get("params", {})

            try:
                result = await handle_mcp_request(method, params)

                if request_id is None or result is None:
                    continue

                if "error" in result:
                    response = {
                        "jsonrpc": "2.0",
                        "id": request_id,
                        "error": {"code": -32000, "message": result["error"]}
                    }
                else:
                    response = {"jsonrpc": "2.0", "id": request_id, "result": result}

                print(json.dumps(response), flush=True)

            except Exception as e:
                log(f"Error handling request: {type(e).__name__} - {e}")
                import traceback
                log(traceback.format_exc())

                error_response = {
                    "jsonrpc": "2.0",
                    "id": request_id,
                    "error": {"code": -32603, "message": "Internal error", "data": str(e)}
                }
                print(json.dumps(error_response), flush=True)

        except KeyboardInterrupt:
            log("Keyboard interrupt received, shutting down")
            break
        except Exception as e:
            log(f"Main loop error: {type(e).__name__} - {e}")
            import traceback
            log(traceback.format_exc())

    if ws_connection:
        await ws_connection.close()
    log("Unity Pet MCP Bridge stopped")


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass
    except Exception as e:
        logger.error(f"Fatal error: {e}")
        import traceback
        logger.error(traceback.format_exc())
