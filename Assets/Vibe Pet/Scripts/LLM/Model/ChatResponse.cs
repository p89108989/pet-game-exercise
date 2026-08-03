using Newtonsoft.Json;

namespace PolarAI.Scripts.AICore.Groq.Model
{
    /// <summary>Groq Chat Completions API 的回應結構。</summary>
    public class ChatResponse
    {
        [JsonProperty("choices")]
        public Choice[] Choices;

        public class Choice
        {
            [JsonProperty("message")]
            public ChatMessage Message;

            [JsonProperty("finish_reason")]
            public string FinishReason;
        }
    }
}
