using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;

namespace WmsClient.Views;

/// <summary>
/// 登录页（程序名 rg2402_11_12_13_login）。窗口隐藏了系统标题栏，
/// 按在背景（Panel 本身或柔光圆）上可拖动窗口，双击切换最大化；卡片和输入框不受影响。
/// </summary>
public partial class LoginView : UserControl
{
    public LoginView() => InitializeComponent();

    private void OnBackgroundPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not (Panel or Ellipse)) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (TopLevel.GetTopLevel(this) is not Window window) return;

        if (e.ClickCount == 2)
        {
            window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            return;
        }
        if (window.WindowState == WindowState.Normal) window.BeginMoveDrag(e);
    }
}
