using Avalonia.Controls;
using Avalonia.Interactivity;

namespace WmsClient.Dialogs;

/// <summary>统一的提示 / 确认对话框。确定 → Close(true)；取消或关闭 → 返回 null/false。</summary>
public partial class MessageDialog : Window
{
    public MessageDialog() => InitializeComponent();

    private void OnOkClick(object? sender, RoutedEventArgs e) => Close(true);
}
