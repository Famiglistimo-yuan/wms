using Avalonia.Controls;
using Avalonia.Input;

namespace WmsClient.Controls;

/// <summary>分页条（对应 ViewModels.Pager）：回车等同点「跳转」。</summary>
public partial class PagerControl : UserControl
{
    public PagerControl() => InitializeComponent();

    private void OnJumpKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not ViewModels.Pager pager) return;
        e.Handled = true;
        pager.JumpCommand.Execute(null);
    }
}
