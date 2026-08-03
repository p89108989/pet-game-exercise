using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// 讓 AI 透過 MCP（經由 Tools/InGameMCP/simple_mcp_bridge.py）在 Play 模式下操控寵物。
/// 內建一個輕量 WebSocket Server，於背景執行緒接收指令，實際操作動作仍在主執行緒（Update）執行。
/// 掛在場景中任意一個常駐 GameObject 上即可，不需要掛在寵物本身。
/// </summary>
public class PetMCPServer : MonoBehaviour
{
    [Header("Server")]
    [Tooltip("需與 simple_mcp_bridge.py 的 UNITY_PORT 環境變數一致")]
    [SerializeField] private int port = 8765;

    [Header("Target")]
    [Tooltip("要被 AI 操控的寵物 Transform，留空則自動尋找場景中第一個 PetDragController")]
    [SerializeField] private Transform petTransform;

    private TcpListener listener;
    private Thread serverThread;
    private bool isRunning;
    private readonly Queue<Action> mainThreadActions = new Queue<Action>();

    void Start()
    {
        Application.runInBackground = true;

        if (petTransform == null)
        {
            var pet = FindObjectOfType<PetDragController>();
            if (pet != null)
            {
                petTransform = pet.transform;
            }
            else
            {
                Debug.LogWarning("[PetMCPServer] 找不到寵物！請在 Inspector 中設置 Pet Transform");
            }
        }

        StartServer();
    }

    void Update()
    {
        // 網路執行緒收到的指令先排入佇列，統一在主執行緒執行，避免跨執行緒操作 Transform
        lock (mainThreadActions)
        {
            while (mainThreadActions.Count > 0)
            {
                mainThreadActions.Dequeue().Invoke();
            }
        }
    }

    void OnDestroy()
    {
        StopServer();
    }

    void OnApplicationQuit()
    {
        StopServer();
    }

    private void StartServer()
    {
        try
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            isRunning = true;

            serverThread = new Thread(AcceptClients) { IsBackground = true };
            serverThread.Start();

            Debug.Log($"[PetMCPServer] 伺服器已啟動，監聽埠 {port}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[PetMCPServer] 啟動失敗: {e.Message}");
        }
    }

    private void StopServer()
    {
        isRunning = false;
        listener?.Stop();
        serverThread?.Join(1000);
    }

    private void AcceptClients()
    {
        while (isRunning)
        {
            try
            {
                TcpClient client = listener.AcceptTcpClient();
                var clientThread = new Thread(() => HandleClient(client)) { IsBackground = true };
                clientThread.Start();
            }
            catch
            {
                // listener.Stop() 會讓 AcceptTcpClient 拋例外，屬正常關閉流程
            }
        }
    }

    private void HandleClient(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[4096];

        try
        {
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            string request = Encoding.UTF8.GetString(buffer, 0, bytesRead);

            if (!request.Contains("Upgrade: websocket"))
                return;

            byte[] handshake = Encoding.UTF8.GetBytes(BuildHandshakeResponse(request));
            stream.Write(handshake, 0, handshake.Length);
            Debug.Log("[PetMCPServer] 客戶端已連接");

            while (isRunning && client.Connected)
            {
                if (stream.DataAvailable)
                {
                    bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead <= 0) break;

                    string message = DecodeFrame(buffer, bytesRead);
                    if (!string.IsNullOrEmpty(message))
                        ProcessMessage(message, stream);
                }

                Thread.Sleep(10);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[PetMCPServer] 客戶端錯誤: {e.Message}");
        }
        finally
        {
            client.Close();
            Debug.Log("[PetMCPServer] 客戶端已斷開");
        }
    }

    private string BuildHandshakeResponse(string request)
    {
        string key = "";
        foreach (var line in request.Split('\n'))
        {
            var headerLine = line.Trim('\r');
            if (headerLine.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase))
            {
                key = headerLine.Substring("Sec-WebSocket-Key:".Length).Trim();
                break;
            }
        }

        string acceptKey = Convert.ToBase64String(
            System.Security.Cryptography.SHA1.Create().ComputeHash(
                Encoding.UTF8.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));

        return "HTTP/1.1 101 Switching Protocols\r\n" +
               "Upgrade: websocket\r\n" +
               "Connection: Upgrade\r\n" +
               $"Sec-WebSocket-Accept: {acceptKey}\r\n\r\n";
    }

    // 僅處理未分片的文字幀（opcode 0x1），符合 bridge 端送出的訊息格式
    private string DecodeFrame(byte[] buffer, int length)
    {
        if (length < 2) return null;

        byte opcode = (byte)(buffer[0] & 0x0F);
        if (opcode != 0x1) return null;

        bool isMasked = (buffer[1] & 0x80) != 0;
        if (!isMasked) return null;

        int payloadLength = buffer[1] & 0x7F;
        int offset = 2;

        if (payloadLength == 126)
        {
            if (length < 4) return null;
            payloadLength = (buffer[2] << 8) | buffer[3];
            offset = 4;
        }
        else if (payloadLength == 127)
        {
            return null; // 不支援超大訊息
        }

        byte[] mask = new byte[4];
        Array.Copy(buffer, offset, mask, 0, 4);
        offset += 4;

        if (offset + payloadLength > length) return null;

        byte[] payload = new byte[payloadLength];
        for (int i = 0; i < payloadLength; i++)
            payload[i] = (byte)(buffer[offset + i] ^ mask[i % 4]);

        return Encoding.UTF8.GetString(payload);
    }

    private byte[] EncodeFrame(string message)
    {
        byte[] payload = Encoding.UTF8.GetBytes(message);
        int length = payload.Length;
        byte[] frame;

        if (length < 126)
        {
            frame = new byte[2 + length];
            frame[1] = (byte)length;
            Array.Copy(payload, 0, frame, 2, length);
        }
        else
        {
            frame = new byte[4 + length];
            frame[1] = 126;
            frame[2] = (byte)(length >> 8);
            frame[3] = (byte)(length & 0xFF);
            Array.Copy(payload, 0, frame, 4, length);
        }

        frame[0] = 0x81;
        return frame;
    }

    private void ProcessMessage(string message, NetworkStream stream)
    {
        lock (mainThreadActions)
        {
            mainThreadActions.Enqueue(() =>
            {
                try
                {
                    var request = JsonUtility.FromJson<MCPRequest>(message);
                    if (request == null || string.IsNullOrEmpty(request.method))
                    {
                        SendResponse(stream, "{\"error\":\"Invalid request format\"}");
                        return;
                    }

                    SendResponse(stream, HandleRequest(request));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[PetMCPServer] 處理消息錯誤: {e.Message}\n消息內容: {message}");
                    SendResponse(stream, "{\"error\":\"Internal server error\"}");
                }
            });
        }
    }

    // method 名稱需與 simple_mcp_bridge.py 送出的字串保持一致（get_position / move_player / ...）
    private string HandleRequest(MCPRequest request)
    {
        switch (request.method.ToLower())
        {
            case "get_position":
            case "getposition":
                return GetPetPosition();

            case "move_player":
            case "moveplayer":
            case "set_position":
            case "setposition":
                return MovePet(request.x, request.y, request.z);

            case "get_player_info":
            case "getplayerinfo":
                return GetPetInfo();

            case "ping":
                return "{\"success\":true,\"message\":\"pong\"}";

            default:
                Debug.LogWarning($"[PetMCPServer] 未知的請求方法: {request.method}");
                return "{\"error\":\"Unknown method\",\"method\":\"" + request.method + "\"}";
        }
    }

    private void SendResponse(NetworkStream stream, string response)
    {
        try
        {
            byte[] frame = EncodeFrame(response);
            stream.Write(frame, 0, frame.Length);
        }
        catch (Exception e)
        {
            Debug.LogError($"[PetMCPServer] 發送回應失敗: {e.Message}");
        }
    }

    private string GetPetPosition()
    {
        if (petTransform == null) return "{\"error\":\"Pet not found\"}";

        var pos = petTransform.position;
        return $"{{\"success\":true,\"x\":{pos.x},\"y\":{pos.y},\"z\":{pos.z}}}";
    }

    private string MovePet(float x, float y, float z)
    {
        if (petTransform == null) return "{\"error\":\"Pet not found\"}";

        petTransform.position = new Vector3(x, y, z);
        Debug.Log($"[PetMCPServer] 寵物移動到: ({x}, {y}, {z})");

        return $"{{\"success\":true,\"x\":{x},\"y\":{y},\"z\":{z}}}";
    }

    private string GetPetInfo()
    {
        if (petTransform == null) return "{\"error\":\"Pet not found\"}";

        var pos = petTransform.position;
        var rot = petTransform.rotation;
        var scale = petTransform.localScale;

        return $"{{\"success\":true," +
               $"\"position\":{{\"x\":{pos.x},\"y\":{pos.y},\"z\":{pos.z}}}," +
               $"\"rotation\":{{\"x\":{rot.x},\"y\":{rot.y},\"z\":{rot.z},\"w\":{rot.w}}}," +
               $"\"scale\":{{\"x\":{scale.x},\"y\":{scale.y},\"z\":{scale.z}}}," +
               $"\"name\":\"{petTransform.name}\"}}";
    }

    [Serializable]
    private class MCPRequest
    {
        public string method;
        public float x;
        public float y;
        public float z;
    }
}
