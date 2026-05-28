using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CrackManagementUI.Services
{
    public static class DeepSeekClient
    {
        private static readonly HttpClient _http = new HttpClient();
        private static readonly JsonSerializerOptions _jsonOpts = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// 流式调用 DeepSeek API（C# 7.3 兼容版）
        /// </summary>
        public static async Task StreamChatAsync(
            string apiKey,
            string model,
            ChatMessageDto[] history,
            Action<string> onToken,
            Action onComplete,
            Action<string> onError)
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model = model,
                messages = history,
                stream = true,
                temperature = 0.7
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            // ✅ C# 7.3: 使用传统 using 块，不支持 using var
            var response = await _http.PostAsync("https://api.deepseek.com/v1/chat/completions", content);

            if (!response.IsSuccessStatusCode)
            {
                var errBody = await response.Content.ReadAsStringAsync();
                onError?.Invoke($"API 请求失败 ({(int)response.StatusCode}): {errBody}");
                response.Dispose(); // ✅ 手动释放资源
                return;
            }

            // ✅ 嵌套 using 块替代 using var
            var stream = await response.Content.ReadAsStreamAsync();
            var reader = new System.IO.StreamReader(stream);
            try
            {
                string line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (line.StartsWith("data: "))
                    {
                        string data = line.Substring(6);
                        if (data == "[DONE]")
                        {
                            onComplete?.Invoke();
                            break;
                        }

                        try
                        {
                            var chunk = JsonSerializer.Deserialize<StreamChunk>(data, _jsonOpts);
                            if (chunk != null && chunk.choices != null && chunk.choices.Length > 0)
                            {
                                var token = chunk.choices[0].delta != null ? chunk.choices[0].delta.content : null;
                                if (!string.IsNullOrEmpty(token))
                                {
                                    onToken?.Invoke(token);
                                }
                            }
                        }
                        catch { /* 忽略 SSE 解析碎片 */ }
                    }
                }
            }
            finally
            {
                // ✅ 手动释放资源（C# 7.3 必须显式调用 Dispose）
                reader.Dispose();
                stream.Dispose();
                response.Dispose();
            }
        }
    }

    // ================= API 数据模型 =================
    public class ChatMessageDto
    {
        public string role { get; set; }
        public string content { get; set; }
    }

    public class StreamChunk
    {
        public Choice[] choices { get; set; }
    }

    public class Choice
    {
        public Delta delta { get; set; }
    }

    public class Delta
    {
        public string content { get; set; }
    }
}