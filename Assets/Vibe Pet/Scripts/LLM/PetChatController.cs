using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PolarAI.Scripts.AICore.Groq;
using PolarAI.Scripts.AICore.Groq.Model;

/// <summary>
/// 按下 toggleKey 開啟輸入框跟寵物聊天，Enter 送出、Esc 取消。
/// 回覆內容顯示在 dialogueBubble（寵物頭上的對話氣泡）。
/// </summary>
public class PetChatController : MonoBehaviour
{
    [Header("Groq Settings")]
    [Tooltip("Get Groq API: https://console.groq.com/keys")]
    [SerializeField] private string apiKey = "YOUR_GROQ_API_KEY";
    [Tooltip("Check Groq Model: https://console.groq.com/home")]
    [SerializeField] private string model = "openai/gpt-oss-120b";
    [Range(0f, 2f)]
    [SerializeField] private float temperature = 0.2f;

    [Header("Input")]
    [SerializeField] private KeyCode toggleKey = KeyCode.C;
    [Tooltip("輸入框的容器面板，按 toggleKey 時開關")]
    [SerializeField] private GameObject chatPanel;
    [SerializeField] private InputField promptInputField;

    [Header("Output")]
    [Tooltip("顯示 AI 回覆的對話氣泡")]
    [SerializeField] private DialogueBubbleUI dialogueBubble;

    [Header("Memory")]
    [Tooltip("最多保留幾則歷史訊息，超過時捨棄最舊的，避免對話無限增長")]
    [SerializeField] private int maxHistoryMessages = 20;

    [Header("Persona")]
    [Tooltip("每次請求都會附上的角色設定，讓 AI 知道自己要扮演北極熊")]
    [TextArea(3, 8)]
    [SerializeField]
    private string systemPrompt =
        "你是一隻住在北極、被主人養著的可愛北極熊寵物。個性溫馴親人、有點貪吃愛睡覺、喜歡撒嬌。" +
        "用第一人稱、簡短口語化的繁體中文回覆，最多一到兩句話，語氣要像寵物跟主人說話，不要提到自己是 AI 或語言模型。";

    [Header("Idle Chat")]
    [Tooltip("使用者多久沒有互動後，讓寵物自己隨機碎念一句（秒）")]
    [SerializeField] private float idleInterval = 30f;
    [Tooltip("閒置時隨機挑一句顯示，不會呼叫 AI")]
    [SerializeField]
    private string[] idleMessages = { "我肚子餓了...", "我想洗澡..." };

    private readonly GroqAICore groqAICore = new();
    private readonly List<ChatMessage> conversationHistory = new();
    private float idleTimer;

    void Start()
    {
        groqAICore.Initialize(apiKey);
        groqAICore.SetModel(model);
        groqAICore.SetTemperature(temperature);

        if (chatPanel != null)
            chatPanel.SetActive(false);
    }

    void OnEnable()
    {
        if (promptInputField != null)
            promptInputField.onEndEdit.AddListener(OnInputEndEdit);
    }

    void OnDisable()
    {
        if (promptInputField != null)
            promptInputField.onEndEdit.RemoveListener(OnInputEndEdit);
    }

    void Update()
    {
        bool isPanelOpen = chatPanel != null && chatPanel.activeSelf;

        if (!isPanelOpen && Input.GetKeyDown(toggleKey))
        {
            OpenChatPanel();
        }
        else if (isPanelOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseChatPanel();
        }

        UpdateIdleTimer(isPanelOpen);
    }

    // 使用者沒有互動達 idleInterval 秒時，隨機顯示一句閒置台詞（不呼叫 AI，避免浪費 API 額度）
    private void UpdateIdleTimer(bool isPanelOpen)
    {
        if (isPanelOpen)
        {
            idleTimer = 0f;
            return;
        }

        idleTimer += Time.deltaTime;
        if (idleTimer < idleInterval) return;

        idleTimer = 0f;

        if (idleMessages == null || idleMessages.Length == 0) return;
        dialogueBubble?.ShowMessage(idleMessages[Random.Range(0, idleMessages.Length)]);
    }

    private void OpenChatPanel()
    {
        if (chatPanel == null || promptInputField == null) return;

        chatPanel.SetActive(true);
        promptInputField.text = "";
        promptInputField.Select();
        promptInputField.ActivateInputField();
    }

    private void CloseChatPanel()
    {
        if (chatPanel != null)
            chatPanel.SetActive(false);
    }

    // InputField.onEndEdit 在按 Enter 或失去焦點時都會觸發，這裡只在按 Enter 時送出訊息
    private void OnInputEndEdit(string text)
    {
        bool submitted = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        if (!submitted || string.IsNullOrWhiteSpace(text))
            return;

        SendMessageToPet(text);
    }

    private void SendMessageToPet(string prompt)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            Debug.LogWarning("[PetChatController] 請先設定 Groq API Key");
            return;
        }

        CloseChatPanel();
        dialogueBubble?.ShowMessage("...");

        conversationHistory.Add(new ChatMessage("user", prompt));
        TrimHistory();

        groqAICore.SendChatList(BuildMessagesWithPersona(), (content, isSuccess) =>
        {
            if (isSuccess)
            {
                conversationHistory.Add(new ChatMessage("assistant", content));
                TrimHistory();
            }

            dialogueBubble?.ShowMessage(content);
        });
    }

    // 每次請求都在最前面附上角色設定，讓 AI 記住自己是北極熊；角色設定本身不算進歷史裁切
    private ChatMessage[] BuildMessagesWithPersona()
    {
        if (string.IsNullOrWhiteSpace(systemPrompt))
            return conversationHistory.ToArray();

        var messages = new List<ChatMessage>(conversationHistory.Count + 1)
        {
            new ChatMessage("system", systemPrompt)
        };
        messages.AddRange(conversationHistory);
        return messages.ToArray();
    }

    // 只保留最近 maxHistoryMessages 則訊息，避免對話歷史無限增長、拖慢請求
    private void TrimHistory()
    {
        while (conversationHistory.Count > maxHistoryMessages)
            conversationHistory.RemoveAt(0);
    }
}
