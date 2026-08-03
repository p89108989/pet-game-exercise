using Newtonsoft.Json;

namespace PolarAI.Scripts.AICore.Groq.Model
{
    /// <summary>送往 Groq Chat Completions API 的請求 body。</summary>
    public class ChatRequest
    {
        [JsonProperty("model")]
        public string Model;

        [JsonProperty("temperature")]
        public float Temperature;

        [JsonProperty("messages")]
        public ChatMessage[] Messages;
    }
}
