using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace WmsClient.Views;

/// <summary>
/// 主界面（程序名 rg2402_11_12_13_main）：侧栏菜单 + 内容区切换子程序面板。
/// 窗口隐藏了系统标题栏，顶栏充当拖动区：按住拖动移动窗口，双击切换最大化。
/// </summary>
public partial class ShellView : UserControl
{
    public ShellView()
    {
        InitializeComponent();
        // macOS 的红绿灯按钮叠在客户区左上角，顶栏内容避让
        if (OperatingSystem.IsMacOS()) TopBar.Padding = new Thickness(78, 8, 12, 8);
    }

    private void OnTitleBarPressed(object? sender, PointerPressedEventArgs e)
    {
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
