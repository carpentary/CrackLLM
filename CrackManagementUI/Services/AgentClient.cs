using System;
using System.Net.Http;
using System.Text;
using System.Text.Json; // 保留引用，但下面使用全限定名避免冲突
using System.Threading.Tasks;

namespace CrackManagementUI.Services
{
    public class AgentChunk
    {
        public string type { get; set; }
        public string content { get; set; }
        public OperationData data { get; set; }
    }

    public class OperationData
    {
        public string action { get; set; }
        // 使用全限定名解决 Newtonsoft.Json 冲突
        public System.Text.Json.JsonElement @params { get; set; }
    }

    public static class AgentClient
    {
        private static readonly HttpClient _http = new HttpClient
        {
            BaseAddress = new Uri("http://127.0.0.1:8000"),
            Timeout = TimeSpan.FromSeconds(30)
        };

        public static async Task StreamChatAsync(string agentType, string userInput, Action<AgentChunk> onChunk)
        {
            var payload = new { agent_type = agentType, user_input = userInput };
            // ✅ 使用全限定名明确调用 System.Text.Json
            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // ✅ C# 7.3 必须使用传统 using 块，不支持 using var
            using (var response = await _http.PostAsync("/api/chat/stream", content))
            {
                response.EnsureSuccessStatusCode();

                using (var stream = await response.Content.ReadAsStreamAsync())
                {
                    using (var reader = new System.IO.StreamReader(stream))
                    {
                        string line;
                        while ((line = await reader.ReadLineAsync()) != null)
                        {
                            if (line.StartsWith("data: "))
                            {
                                try
                                {
                                    var rawJson = line.Substring(6);
                                    var chunk = System.Text.Json.JsonSerializer.Deserialize<AgentChunk>(rawJson);
                                    onChunk?.Invoke(chunk);
                                }
                                catch { /* 忽略解析失败的碎片行 */ }
                            }
                        }
                    }
                }
            }
        }
    }
}