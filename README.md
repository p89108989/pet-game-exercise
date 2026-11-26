# Polar Pet — AI-Assisted Pet Interaction Game

![Unity](https://img.shields.io/badge/Unity-6000.0.74f1-black?logo=unity)
![C#](https://img.shields.io/badge/Language-C%23-512BD4)
![Development](https://img.shields.io/badge/Development-Vibe%20Coding-blue)
![AI](https://img.shields.io/badge/AI-Claude-orange)

## 專案簡介｜Overview

Polar Pet 是一款基於 Unity 開發的 2D 寵物互動遊戲練習專案，以 Vibe Coding 作為主要開發方式，透過大型語言模型（LLM）輔助遊戲功能實作與程式碼開發。

本專案除了探索 AI 輔助遊戲開發的可行性，也著重於如何透過明確的開發規範與限制，引導 LLM 產出具有一致性、可維護性及可擴展性的程式碼，在提升開發效率的同時兼顧軟體工程品質。

## 遊戲功能｜Game Features

遊戲以以下功能作為開發目標：

- **寵物互動（Pet Interaction）**：透過滑鼠拖曳等方式與場景中的寵物互動。
- **道具系統（Item System）**：從 UI 拖曳道具至遊戲場景，實現道具與寵物之間的互動。
- **AI 對話（AI Conversation）**：透過外部 API 串接大型語言模型，提供寵物對話功能。
- **2D 場景呈現（2D Rendering）**：使用 Unity Sprite Renderer 呈現寵物及互動道具。
- **參數化設定（Inspector Configuration）**：透過 Unity Inspector 管理可調整的遊戲參數，降低功能調整時修改程式碼的成本。

## AI 輔助開發｜AI-Assisted Development

本專案採用 Vibe Coding 的開發方式，由開發者定義遊戲需求、功能方向及技術限制，並利用 LLM 輔助程式碼生成與功能實作。

不同於完全依賴 AI 自由生成程式碼，本專案透過 `CLAUDE.md` 建立專案層級的開發規範，使 LLM 在既定的技術框架與限制下進行開發，降低程式碼風格不一致、過度設計及非必要功能生成等問題。

### LLM 開發規範

透過 [CLAUDE.md](./CLAUDE.md) 定義以下開發原則：

| 規範項目 | 說明 |
|---|---|
| Incremental Development | 採用漸進式開發，限制單次功能實作範圍 |
| Coding Convention | 統一 C# 命名方式、程式碼格式與類別結構 |
| Unity Lifecycle | 明確規範 Unity 各生命週期方法的使用時機 |
| Encapsulation | 兼顧欄位封裝與 Inspector 操作便利性 |
| Performance | 降低每幀運算、重複搜尋及不必要的 GC 分配 |
| Memory Management | 規範物件重用、資源釋放與事件管理 |
| Maintainability | 避免過度複雜的設計，提高程式碼可讀性 |
| Modularity | 鼓勵模組化、低耦合及組合式設計 |
| Documentation | 要求適當的程式碼註解與文件說明 |

上述規範作為 LLM 開發過程中的共同指引，而非僅透過單次 Prompt 控制程式碼生成結果。

### 開發流程｜Development Workflow

1. 定義遊戲功能與開發需求。
2. 透過 `CLAUDE.md` 建立開發規範及限制。
3. 由 LLM 根據需求與規範進行功能實作。
4. 檢查生成結果與實際遊戲行為。
5. 根據執行結果修正需求或程式碼。
6. 逐步擴充功能並持續迭代。

## 技術與工具｜Tech Stack

| Category | Technology |
|---|---|
| Game Engine | Unity 6（6000.0.74f1） |
| Programming Language | C# |
| Rendering | Unity 2D / Sprite Renderer |
| Game UI | Unity UI |
| AI-Assisted Development | Claude |
| LLM Instruction Management | CLAUDE.md |
| Version Control | Git / GitHub |

## 專案結構｜Project Structure

- `Assets/` — 遊戲資源、場景及程式腳本
- `Packages/` — Unity 套件與相依性設定
- `ProjectSettings/` — Unity 專案設定
- `Tools/InGameMCP/` — MCP 相關工具
- `.claude/` — Claude 相關設定
- `.cursor/rules/` — Cursor 開發規則
- `CLAUDE.md` — LLM 專案背景與開發規範

## 執行方式｜Getting Started

### Requirements

- Unity Hub
- Unity Editor 6000.0.74f1
- Git

### Installation

1. Clone this repository.

   `git clone https://github.com/p89108989/pet-game-exercise.git`

2. 使用 Unity Hub 匯入專案資料夾。
3. 使用對應版本的 Unity Editor 開啟專案。
4. 等待 Unity 完成資源匯入與套件安裝。
5. 開啟遊戲場景並進入 Play Mode。

若使用 AI 對話功能，需依實際 API 串接方式完成相關設定。

## 專案目標｜Project Objectives

本專案旨在探索：

- Vibe Coding 在 Unity 遊戲開發中的應用。
- 透過文件化規範控制 LLM 生成程式碼的方式。
- AI 輔助開發與傳統軟體工程原則的結合。
- 在快速原型開發的同時兼顧程式碼品質。
- 降低 AI 輔助開發過程中潛在的技術債務。

本專案不僅著重於遊戲功能的實作，也將 LLM 的開發行為管理與人機協作流程視為重要的實踐目標。

## Development Status

Experimental Project / AI-Assisted Game Development

本專案定位為個人遊戲開發與 AI 輔助軟體工程的實驗性練習專案。
