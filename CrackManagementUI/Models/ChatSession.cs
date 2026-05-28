using CrackManagementUI.ViewModels;
using Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;

namespace CrackManagementUI.Models
{
    // 🔹 会话元数据（用于历史列表显示）
    public class ChatSession
    {
        [JsonProperty("sessionId")]
        public string SessionId { get; set; } = Guid.NewGuid().ToString();

        [JsonProperty("title")]
        public string Title { get; set; } = "New Chat";

        [JsonProperty("agentType")]
        public string AgentType { get; set; } = "Normal";  // Normal | Modeling | Analyzing

        [JsonProperty("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [JsonProperty("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        [JsonProperty("messageCount")]
        public int MessageCount { get; set; } = 0;

        // 🔹 临时属性：用于 UI 显示（不参与序列化）
        [JsonIgnore]
        public string TimeAgo
        {
            get
            {
                var span = DateTime.Now - UpdatedAt;
                if (span.TotalMinutes < 1) return "Just now";
                if (span.TotalHours < 1) return $"{(int)span.TotalMinutes}m ago";
                if (span.TotalDays < 1) return $"{(int)span.TotalHours}h ago";
                return UpdatedAt.ToString("MMM d, yyyy");
            }
        }

        [JsonIgnore]
        public string AgentIcon
        {
            get
            {
                switch (AgentType)
                {
                    case "Modeling": return "🏗️";
                    case "Analyzing": return "📊";
                    default: return "💬";
                }
            }
        }
    }

    // 🔹 完整会话数据（含消息列表，用于存储/加载）
    public class ChatSessionData : ChatSession
    {
        [JsonProperty("messages")]
        public ObservableCollection<ChatMessage> Messages { get; set; }
            = new ObservableCollection<ChatMessage>();
    }
}