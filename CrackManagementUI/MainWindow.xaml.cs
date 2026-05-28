using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;  // 🔹 添加这个 using，用于 VisualTreeHelper
using CrackManagementUI.Models;
using CrackManagementUI.ViewModels;

namespace CrackManagementUI
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new CrackManagementUI.ViewModels.MainViewModel(this);

            // 🔹 监听窗口加载完成，用于调试绑定
            this.Loaded += (s, e) =>
            {
                // ✅ 只声明一次 vm
                if (DataContext is MainViewModel vm)
                {
                    // 1. 查找 ItemsControl（用于调试）
                    var itemsControl = FindChild<ItemsControl>(this, "ChatItemsControl");
                    if (itemsControl != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"[UI DEBUG] ItemsControl 找到: {itemsControl.Name}");
                        System.Diagnostics.Debug.WriteLine($"[UI DEBUG] ItemsSource: {itemsControl.ItemsSource?.GetType().Name ?? "null"}");
                        System.Diagnostics.Debug.WriteLine($"[UI DEBUG] Items.Count: {itemsControl.Items.Count}");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("[UI DEBUG] ❌ 未找到 ItemsControl！检查 x:Name='ChatItemsControl'");
                    }

                    // 2. 强制刷新绑定（用 public 方法）
                    //vm.RefreshMessagesBinding();
                    System.Diagnostics.Debug.WriteLine($"[UI DEBUG] 强制触发 Messages 通知，当前数量: {vm.Messages.Count}");
                }
            };

            // 🔹 监听消息集合变化，自动滚动到底部
            if (DataContext is MainViewModel vmScroll)  // 🔹 用不同变量名避免冲突
            {
                vmScroll.Messages.CollectionChanged += (s, e) =>
                {
                    System.Windows.Threading.DispatcherTimer timer = null;
                    timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    timer.Tick += (s2, e2) =>
                    {
                        timer.Stop();
                        ChatScrollViewer?.ScrollToEnd();
                    };
                    timer.Start();
                };
            }

            // 🔍 调试日志
            System.Diagnostics.Debug.WriteLine($"[DEBUG] DataContext Type: {DataContext?.GetType().FullName}");
            System.Diagnostics.Debug.WriteLine($"[DEBUG] Messages Count: {(DataContext as MainViewModel)?.Messages.Count}");
        }

        // 🔹 辅助方法：递归查找子控件
        private T FindChild<T>(DependencyObject parent, string childName) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild && (child as FrameworkElement)?.Name == childName)
                    return (T)child;

                var childOfChild = FindChild<T>(child, childName);
                if (childOfChild != null)
                    return childOfChild;
            }
            return null;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        }


        // 🔹 回车发送，Shift+Enter 换行
        private void ChatInputBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
            {
                e.Handled = true;
                if (DataContext is CrackManagementUI.ViewModels.MainViewModel vm)
                {
                    vm.SendCommand?.Execute(null);
                }
            }
        }

        // 🔹 在 MainWindow.xaml.cs 的 MainWindow 类中添加
        private void DeleteBtn_Click(object sender, RoutedEventArgs e)
        {
            // ✅ 按钮的 DataContext 就是 ChatSession（继承自 Border）
            if (sender is Button && (sender as Button).DataContext is ChatSession session)
            {
                if (MessageBox.Show($"Are you sure to delete「{session.Title}」？", "Yes",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    (DataContext as MainViewModel)?.DeleteHistoryItemCommand?.Execute(session);
                }
            }
        }

        private void HistoryItem_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is System.Windows.Controls.Button) return;

            if (sender is System.Windows.Controls.Grid grid &&
                grid.DataContext is CrackManagementUI.Models.ChatSession session)
            {
                (DataContext as MainViewModel)?.LoadSessionCommand?.Execute(session.SessionId);
            }
        }

        // 🔹 最小化/关闭按钮
        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => this.WindowState = WindowState.Minimized;
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                // 保存当前会话再关闭
                var method = vm.GetType().GetMethod("SaveCurrentSession",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                method?.Invoke(vm, null);
            }
            this.Close();
        }

    }
}