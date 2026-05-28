using CrackManagementUI.Models;
using CrackManagementUI.ViewModels;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace CrackManagementUI.Services
{
    public static class ChatHistoryService
    {
        // 🔹 会话存储路径：%LOCALAPPDATA%\CrackManagement\Sessions\
        private static readonly string _sessionsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CrackManagement",
            "Sessions");

        static ChatHistoryService()
        {
            if (!Directory.Exists(_sessionsDir))
                Directory.CreateDirectory(_sessionsDir);
        }

        // 🔹 获取所有会话元数据（用于历史列表）
        public static List<ChatSession> GetAllSessions()
        {
            var sessions = new List<ChatSession>();
            foreach (var file in Directory.GetFiles(_sessionsDir, "*.json"))
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var data = JsonConvert.DeserializeObject<ChatSessionData>(json);
                    if (data != null)
                        sessions.Add(new ChatSession
                        {
                            SessionId = data.SessionId,
                            Title = data.Title,
                            AgentType = data.AgentType,
                            CreatedAt = data.CreatedAt,
                            UpdatedAt = data.UpdatedAt,
                            MessageCount = data.MessageCount
                        });
                }
                catch { /* 忽略损坏文件 */ }
            }
            // 🔹 按更新时间倒序排列（最新的在前）
            return sessions.OrderByDescending(s => s.UpdatedAt).ToList();
        }

        // 🔹 加载指定会话的完整数据
        public static ChatSessionData LoadSession(string sessionId)
        {
            var filePath = Path.Combine(_sessionsDir, $"{sessionId}.json");
            if (!File.Exists(filePath)) return null;

            try
            {
                var json = File.ReadAllText(filePath);
                return JsonConvert.DeserializeObject<ChatSessionData>(json);
            }
            catch { return null; }
        }

        // 🔹 保存会话数据（自动更新 UpdatedAt）
        public static void SaveSession(ChatSessionData session)
        {
            session.UpdatedAt = DateTime.Now;
            session.MessageCount = session.Messages?.Count ?? 0;

            // 🔹 自动生成标题：取第一条用户消息的前 30 字符
            if (session.Title == "New Chat" && session.Messages?.Count > 0)
            {
                var firstUserMsg = session.Messages.FirstOrDefault(m => m.IsUser);
                if (firstUserMsg != null)
                {
                    var preview = firstUserMsg.Content?.Trim().Replace("\n", " ");
                    session.Title = string.IsNullOrEmpty(preview) ? "New Chat"
                        : (preview.Length > 30 ? preview.Substring(0, 30) + "..." : preview);
                }
            }

            var filePath = Path.Combine(_sessionsDir, $"{session.SessionId}.json");
            File.WriteAllText(filePath, JsonConvert.SerializeObject(session, Formatting.Indented));
        }

        // 🔹 删除会话文件
        public static bool DeleteSession(string sessionId)
        {
            try
            {
                var filePath = Path.Combine(_sessionsDir, $"{sessionId}.json");
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    return true;
                }
            }
            catch { }
            return false;
        }

        // 🔹 创建新会话（初始状态）
        public static ChatSessionData CreateNewSession(string agentType = "Normal")
        {
            return new ChatSessionData
            {
                SessionId = Guid.NewGuid().ToString(),
                AgentType = agentType,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Title = "New Chat",
                Messages = new ObservableCollection<ChatMessage>()
            };
        }

        public static void MigrateLegacyHistory(string legacyFilePath)
        {
            if (!File.Exists(legacyFilePath)) return;
            try
            {
                var json = File.ReadAllText(legacyFilePath);
                var messages = JsonConvert.DeserializeObject<List<ChatMessage>>(json);
                if (messages != null && messages.Count > 0)
                {
                    var session = CreateNewSession("Normal");
                    session.Title = "Legacy Chat (Imported)";
                    foreach (var msg in messages)
                        session.Messages.Add(msg);
                    SaveSession(session);

                    // 备份旧文件
                    var backupPath = legacyFilePath + ".bak";
                    if (!File.Exists(backupPath))
                        File.Move(legacyFilePath, backupPath);
                }
            }
            catch { /* 忽略迁移错误 */ }
        }
    }
}