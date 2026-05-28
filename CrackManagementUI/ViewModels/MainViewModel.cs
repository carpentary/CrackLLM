using CrackManagementUI.Models;
using CrackManagementUI.Services;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace CrackManagementUI.ViewModels
{
    // ================= 🔹 ChatMessage 模型 =================
    public class ChatMessage : INotifyPropertyChanged
    {
        private string _content;
        public string Content
        {
            get => _content;
            set { _content = value; OnPropertyChanged(); }
        }

        public string FormattedContent
        {
            get
            {
                if (string.IsNullOrEmpty(_content)) return _content;
                return _content
                    .Replace("**", "").Replace("*", "")
                    .Replace("### ", "").Replace("## ", "").Replace("# ", "")
                    .Replace("- ", "• ").Replace("\n", "\n");
            }
        }

        public bool IsUser { get; set; }
        public string Time { get; } = DateTime.Now.ToString("HH:mm");

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // 🔹 新增 Agent 模型
    public class AgentItem : INotifyPropertyChanged
    {
        public string AgentType { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
        public string IconBg { get; set; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }


    // ================= 🔹 其他模型 =================
    public class DefectItem
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public string Location { get; set; }
        public double Severity { get; set; }
        public string Status { get; set; }
    }

    public class LogItem
    {
        public DateTime Time { get; set; }
        public string Message { get; set; }
        public string Type { get; set; }
    }

    // ================= 🔹 主 ViewModel =================
    public class MainViewModel : INotifyPropertyChanged
    {
        // 🔹 在 MainViewModel 中初始化
        public ObservableCollection<AgentItem> AgentList { get; } = new ObservableCollection<AgentItem>
            {
                new AgentItem { AgentType = "Modeling", Name = "Modeling Agent", Description = "3D Build & Inspect", Icon = "🏠", IconBg = "#DBEAFE" },
                new AgentItem { AgentType = "Analyzing", Name = "Analyzing Agent", Description = "Data, Report & QA", Icon = "📊", IconBg = "#F3E8FF" }
            };
        private readonly System.Windows.Threading.Dispatcher _uiDispatcher;

        #region 🔹 Dashboard 属性

        private string _selectedAgent = "Modeling";
        public string SelectedAgent
        {
            get => _selectedAgent;
            set { _selectedAgent = value; OnPropertyChanged(); }
        }
        public bool IsModeling => SelectedAgent == "Modeling";
        public bool IsAnalyzing => SelectedAgent == "Analyzing";

        private string _dashTab = "Overview";
        public string DashTab
        {
            get => _dashTab;
            set { _dashTab = value; OnPropertyChanged(); }
        }
        public bool IsTabOverview => DashTab == "Overview";
        public bool IsTabTable => DashTab == "Table";

        private ObservableCollection<DefectItem> _defectTableData;
        public ObservableCollection<DefectItem> DefectTableData
        {
            get => _defectTableData;
            set { _defectTableData = value; OnPropertyChanged(); }
        }

        private ObservableCollection<LogItem> _logData;
        public ObservableCollection<LogItem> LogData
        {
            get => _logData;
            set { _logData = value; OnPropertyChanged(); }
        }

        public int TotalDefects { get; set; } = 139;
        public int CrackCount { get; set; } = 85;
        public int SpallingCount { get; set; } = 42;
        public int RebarCount { get; set; } = 12;
        #endregion

        #region 🔹 Chat 属性
        private string _chatInput;
        public string ChatInput
        {
            get => _chatInput;
            set { _chatInput = value; OnPropertyChanged(); }
        }

        private ObservableCollection<ChatMessage> _messages;
        public ObservableCollection<ChatMessage> Messages
        {
            get => _messages;
            set { _messages = value; OnPropertyChanged(); }
        }

        private readonly List<ChatMessageDto> _chatHistory = new List<ChatMessageDto>();
        private ChatMessage _currentAiMsg;

        // 🔹 会话管理属性
        private ChatSessionData _currentSession;
        public ChatSessionData CurrentSession
        {
            get => _currentSession;
            set { _currentSession = value; OnPropertyChanged(); }
        }

        private ObservableCollection<ChatSession> _historySessions;
        public ObservableCollection<ChatSession> HistorySessions
        {
            get => _historySessions;
            set { _historySessions = value; OnPropertyChanged(); }
        }

        private string _currentAgentType = "Normal";
        public string CurrentAgentType
        {
            get => _currentAgentType;
            set { _currentAgentType = value; OnPropertyChanged(); }
        }
        #endregion

        #region 🔹 配置与命令
        private const string DEEPSEEK_API_KEY = "sk-417bf29c06b24fbea9ac425376819cd1";
        private const string DEEPSEEK_MODEL = "deepseek-v4-flash";

        public ICommand SendCommand { get; private set; }
        public ICommand SwitchTabCommand { get; }
        public ICommand UploadFileCommand { get; private set; }
        public ICommand NewChatCommand { get; private set; }
        public ICommand LoadSessionCommand { get; private set; }

        // 🔹 新增：纯 Command 绑定用
        public ICommand SwitchAgentCommand { get; private set; }
        public ICommand DeleteHistoryItemCommand { get; private set; }
        #endregion

        private bool CanSend(object param) => !string.IsNullOrWhiteSpace(ChatInput);

        #region 🔹 构造函数
        public MainViewModel(Window ownerWindow)
        {
            _uiDispatcher = ownerWindow?.Dispatcher ?? System.Windows.Application.Current?.Dispatcher;
            Log($"[VM] 构造函数开始，_uiDispatcher: {_uiDispatcher != null}");

            // 初始化命令
            
            SwitchTabCommand = new RelayCommand(param =>
            {
                if (param is string tab) DashTab = tab;
            });

            SendCommand = new RelayCommand(OnSendCommandExecuted, CanSend);
            UploadFileCommand = new RelayCommand(OnUploadFile);

            // 🔹 所有命令都带 object 参数
            NewChatCommand = new RelayCommand(param => CreateNewChat());
            LoadSessionCommand = new RelayCommand(param => LoadSession(param as string));

            // 🔹 新增：纯 Command 绑定命令
            SwitchAgentCommand = new RelayCommand(param =>
            {
                if (param is string type)
                {
                    _currentAgentType = type;
                    SelectedAgent = type;

                    // ✅ 同步 UI 选中状态
                    foreach (var agent in AgentList)
                        agent.IsSelected = agent.AgentType == type;

                    CreateNewChat();
                }
            });

            // 🔹 在 MainViewModel 构造函数中，替换 DeleteHistoryItemCommand 初始化
            DeleteHistoryItemCommand = new RelayCommand(
                param =>
                {
                    Log($"[VM] >>> Execute, param={(param as ChatSession)?.Title ?? "NULL"}");
                    DeleteSession(param as ChatSession);
                },
                param =>
                {
                    // 🔴 调试：记录 CanExecute 调用和参数
                    Log($"[VM] CanExecute called, param={(param as ChatSession)?.Title ?? "NULL"}");
                    return true;
                }
            );

            // 🔹 构造函数内

            // 🔹 强制命令保持可用状态（防止 WPF 缓存拦截）
            CommandManager.InvalidateRequerySuggested();

            // 初始化集合
            Messages = new ObservableCollection<ChatMessage>();
            HistorySessions = new ObservableCollection<ChatSession>();

            // 加载数据
            LoadMockData();
            RefreshHistoryList();

            // 迁移旧版历史（仅执行一次）
            MigrateLegacyHistory();

            // 创建或加载默认会话
            CreateNewChat();

            Log($"[VM] 初始化完成，历史会话数: {HistorySessions.Count}");
        }
        #endregion

        #region 🔹 核心对话逻辑
        private void OnSendCommandExecuted(object param)
        {
            var input = ChatInput?.Trim();
            if (string.IsNullOrEmpty(input)) return;

            ChatInput = "";
            _ = SendToAiAsync(input);
        }

        private void OnUploadFile(object param)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "All Files (*.*)|*.*|JSON (*.json)|*.json|Images (*.png;*.jpg)|*.png;*.jpg",
                Title = "选择文件"
            };

            if (dialog.ShowDialog() == true)
            {
                var filePath = dialog.FileName;
                var fileName = Path.GetFileName(filePath);
                SafeInvoke(() =>
                {
                    Messages.Add(new ChatMessage { Content = $"📎 已选择文件: {fileName}", IsUser = true });
                    SaveCurrentSession();
                    Log($"[File] ✓ 上传: {filePath}");
                });
            }
        }

        public async Task SendToAiAsync(string userInput)
        {
            Log($"[API] >>> SendToAiAsync: '{userInput}'");

            ChatMessage aiMsg = null;
            try
            {
                // 1. 添加用户消息
                SafeInvoke(() =>
                {
                    Messages.Add(new ChatMessage { Content = userInput, IsUser = true });
                    Log($"[UI] ✓ 用户消息已添加");
                });

                // 2. 添加 AI 占位消息
                SafeInvoke(() =>
                {
                    aiMsg = new ChatMessage { Content = "🤖 Thinking...", IsUser = false };
                    Messages.Add(aiMsg);
                    Log($"[UI] ✓ AI 占位消息已添加");
                });

                // 3. 调用 DeepSeek API
                using (var httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromSeconds(30);
                    httpClient.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", DEEPSEEK_API_KEY);

                    var payload = new JObject
                    {
                        ["model"] = DEEPSEEK_MODEL,
                        ["messages"] = new JArray { new JObject { ["role"] = "user", ["content"] = userInput } },
                        ["stream"] = false,
                        ["temperature"] = 0.7
                    };

                    var content = new StringContent(payload.ToString(), System.Text.Encoding.UTF8, "application/json");
                    var response = await httpClient.PostAsync("https://api.deepseek.com/v1/chat/completions", content);

                    if (!response.IsSuccessStatusCode)
                    {
                        var errorBody = await response.Content.ReadAsStringAsync();
                        throw new Exception($"HTTP {(int)response.StatusCode}: {errorBody}");
                    }

                    var responseJson = await response.Content.ReadAsStringAsync();
                    var result = JObject.Parse(responseJson);
                    var fullReply = result["choices"]?[0]?["message"]?["content"]?.ToString();

                    if (string.IsNullOrEmpty(fullReply))
                        throw new Exception("API 返回空内容");

                    Log($"[API] ✓ 解析成功，回复长度: {fullReply?.Length}");

                    // 4. 打字机效果
                    ChatMessage targetMsg = null;
                    SafeInvoke(() =>
                    {
                        for (int i = Messages.Count - 1; i >= 0; i--)
                        {
                            if (!Messages[i].IsUser)
                            {
                                targetMsg = Messages[i];
                                targetMsg.Content = "";
                                break;
                            }
                        }
                    });

                    if (targetMsg == null) return;

                    var sb = new System.Text.StringBuilder();
                    for (int i = 0; i < fullReply.Length; i++)
                    {
                        sb.Append(fullReply[i]);
                        if (i % 5 == 0 || i == fullReply.Length - 1)
                        {
                            string batch = sb.ToString();
                            SafeInvoke(() =>
                            {
                                targetMsg.Content = batch;
                                targetMsg.OnPropertyChanged(nameof(ChatMessage.Content));
                            });
                            await Task.Delay(20);
                        }
                    }
                    Log($"[TYPE] ✓ 打字机完成");
                }

                // 5. 自动保存当前会话
                SaveCurrentSession();
            }
            catch (Exception ex)
            {
                Log($"[ERROR] ❌ {ex.Message}");
                SafeInvoke(() =>
                {
                    var lastAi = Messages.LastOrDefault(m => !m.IsUser);
                    if (lastAi != null)
                        lastAi.Content = $"❌ 错误:\n{ex.Message}";
                    else
                        Messages.Add(new ChatMessage { Content = $"❌ {ex.Message}", IsUser = false });
                });
            }
        }
        #endregion

        #region 🔹 会话管理方法
        private void CreateNewChat()
        {
            // 1. 尝试保存上一个会话（若无用户交互会自动跳过）
            SaveCurrentSession();

            // 2. 创建全新会话实例（此时仅存在于内存，未写入磁盘）
            _currentSession = ChatHistoryService.CreateNewSession(_currentAgentType);
            _currentAgentType = _currentSession.AgentType;

            // 3. 清空 UI 并添加欢迎语
            Messages.Clear();
            string welcome;
            if (_currentAgentType == "Modeling")
                welcome = "🏠 Modeling Agent ready! I can help you import JSON, generate 3D models, and visualize defects in Revit.";
            else if (_currentAgentType == "Analyzing")
                welcome = "📊 Analyzing Agent ready! I can help you analyze defect data, generate reports, and provide QA insights.";
            else
                welcome = "💬 Hello! I'm your BIM assistant. How can I help you today?";

            Messages.Add(new ChatMessage { Content = welcome, IsUser = false });

            // 4. 刷新历史列表（RefreshHistoryList 仅读取磁盘文件，新会话未保存故不会显示）
            RefreshHistoryList();
            Log($"[Session] ✨ 新对话已创建（待用户发言后自动归档）");
        }

        private void LoadSession(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId)) return;

            // 1. 安全保存当前会话
            SaveCurrentSession();

            // 2. 从磁盘加载目标会话
            var session = ChatHistoryService.LoadSession(sessionId);

            // ✅ 防御性编程：文件损坏/为空/被误删时，不无限递归创建新Chat，而是清理脏数据并新建
            if (session == null || session.Messages == null || session.Messages.Count == 0)
            {
                Log($"[Session] ⚠️ 目标会话无效 (ID: {sessionId})，已自动清理并创建新对话");
                ChatHistoryService.DeleteSession(sessionId); // 清理损坏的 .json 文件
                CreateNewChat();
                return;
            }

            // 3. 切换上下文
            _currentSession = session;
            _currentAgentType = session.AgentType;

            // 4. 恢复消息到 UI
            Messages.Clear();
            foreach (var msg in session.Messages) Messages.Add(msg);

            RefreshHistoryList();
            Log($"[Session]  已加载历史: {session.Title}");
        }

        public void DeleteSession(ChatSession session)
        {
            //  日志 1：确认命令已触发
            Log($"[Delete] >>> 命令触发！标题: {session?.Title}, ID: {session?.SessionId}");

            if (session == null)
            {
                Log("[Delete] ❌ 会话对象为空");
                return;
            }

            try
            {
                var filePath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CrackManagement", "Sessions", $"{session.SessionId}.json");

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    Log($"[Delete] ✓ 文件已删除: {session.SessionId}");

                    // 如果删除的是当前正在看的会话，切回新对话
                    if (_currentSession?.SessionId == session.SessionId)
                    {
                        CreateNewChat();
                    }
                    else
                    {
                        RefreshHistoryList();
                    }
                }
                else
                {
                    Log($"[Delete] ⚠️ 文件不存在: {filePath}");
                    RefreshHistoryList(); // 同步 UI 列表
                }
            }
            catch (Exception ex)
            {
                Log($"[Delete] ❌ 异常: {ex.Message}");
            }
        }

        private void SaveCurrentSession()
        {
            if (_currentSession == null) return;

            // ✅ 核心修复：仅当包含至少 1 条用户消息时才落盘，避免欢迎语会话污染历史
            bool hasUserInteraction = Messages.Any(m => m.IsUser);
            if (!hasUserInteraction)
            {
                Log("[Storage] ️ 跳过保存：当前会话无用户交互");
                return;
            }

            _currentSession.Messages = new ObservableCollection<ChatMessage>(Messages);
            _currentSession.AgentType = _currentAgentType;
            ChatHistoryService.SaveSession(_currentSession);
            Log($"[Storage] ✓ 保存会话: {_currentSession.Title} (共 {Messages.Count} 条)");
        }

        private void RefreshHistoryList()
        {
            var sessions = ChatHistoryService.GetAllSessions();
            HistorySessions.Clear();
            foreach (var s in sessions)
                HistorySessions.Add(s);
        }

        // 🔹 [迁移] 导入旧版单文件历史
        private void MigrateLegacyHistory()
        {
            var legacyPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CrackManagement",
                "chat_history.json");

            if (File.Exists(legacyPath))
            {
                ChatHistoryService.MigrateLegacyHistory(legacyPath);
                Log($"[Migration] 旧版历史已迁移");
            }
        }
        #endregion

        #region 🔹 辅助方法
        private void SafeInvoke(Action action)
        {
            if (_uiDispatcher == null)
            {
                action();
                return;
            }
            if (_uiDispatcher.CheckAccess())
                action();
            else
                _uiDispatcher.Invoke(action);
        }

        private void Log(string message)
        {
            Trace.WriteLine($"[CrackHub] {message}");
            Debug.WriteLine($"[CrackHub] {message}");
            try
            {
                var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "CrackHub_Log.txt");
                File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss}] {message}\n");
            }
            catch { }
        }

        private void AddMessage(string content, bool isUser)
        {
            if (_uiDispatcher != null && !_uiDispatcher.CheckAccess())
            {
                _uiDispatcher.Invoke(() => AddMessage(content, isUser));
                return;
            }
            Messages.Add(new ChatMessage { Content = content, IsUser = isUser });
        }

        private void LoadMockData()
        {
            DefectTableData = new ObservableCollection<DefectItem>
            {
                new DefectItem { Id = "CRK-001", Type = "Crack", Location = "Wall A-1", Severity = 0.3, Status = "Open" },
                new DefectItem { Id = "SPL-042", Type = "Spalling", Location = "Column B-3", Severity = 2.1, Status = "Repaired" },
            };
            LogData = new ObservableCollection<LogItem>
            {
                new LogItem { Time = DateTime.Now.AddHours(-2), Message = "Daily inspection completed.", Type = "Info" },
            };
        }
        #endregion

        #region 🔹 INotifyPropertyChanged
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            if (name == nameof(SelectedAgent))
            {
                OnPropertyChanged(nameof(IsModeling));
                OnPropertyChanged(nameof(IsAnalyzing));
            }
            if (name == nameof(DashTab))
            {
                OnPropertyChanged(nameof(IsTabOverview));
                OnPropertyChanged(nameof(IsTabTable));
            }
            if (name == nameof(ChatInput))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
        #endregion
    }
}