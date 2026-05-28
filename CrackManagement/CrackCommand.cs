// CrackManagement/Commands/OpenChatCommand.cs
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Windows; // WPF 引用

namespace CrackManagement.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class OpenChatCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                // 🔹 获取 UI 应用上下文
                var uiApp = commandData.Application;

                // 🔹 实例化 WPF 窗口（传入 ViewModel 或 Revit 上下文）
                var mainWindow = new CrackManagementUI.MainWindow();

                // 🔹 关键：必须用 Show() 非模态显示，否则 Revit 会卡死直到窗口关闭
                mainWindow.Show();

                // 可选：将 Revit 上下文绑定到 ViewModel（后续操作 Revit 时需要）
                // if (mainWindow.DataContext is MainViewModel vm)
                //     vm.SetRevitContext(uiApp);

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = $"启动聊天窗口失败: {ex.Message}";
                return Result.Failed;
            }
        }
    }
}