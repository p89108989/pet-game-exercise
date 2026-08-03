using Newtonsoft.Json;

namespace PolarAI.Scripts.AICore.Groq.Model
{
    /// <summary>Groq Chat Completions API 的單則訊息（role + content）。</summary>
    public class ChatMessage
    {
        [JsonProperty("role")]
        public string Role;

        [JsonProperty("content")]
        public string Content;

        public ChatMessage(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }
}
