using Avalonia;
using Avalonia.Controls;

namespace WmsClient.Services;

/// <summary>主窗口尺寸 / 位置 / 最大化状态的恢复与保存（启动恢复、关闭时保存）。</summary>
public sealed class WindowPlacement
{
    private readonly PreferencesStore _store;

    public WindowPlacement(PreferencesStore store) => _store = store;

    /// <summary>按偏好恢复；尺寸过小或位置跑到屏幕外时不恢复位置。</summary>
    public void Apply(Window window)
    {
        var p = _store.Load();
        if (p.Width is { } w and > 400 && p.Height is { } h and > 300)
        {
            window.Width = w;
            window.Height = h;
        }

        if (p.X is { } x && p.Y is { } y
            && window.Screens?.Primary is { } screen
            && screen.WorkingArea.Contains(new PixelPoint((int)x, (int)y)))
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Position = new PixelPoint((int)x, (int)y);
        }

        if (p.State == nameof(WindowState.Maximized))
            window.WindowState = WindowState.Maximized;
    }

    /// <summary>
    /// 关闭时保存。最大化状态下 Bounds 是全屏尺寸，此时不覆盖上次记录的常规尺寸 / 位置，只记状态。
    /// </summary>
    public void Save(Window window)
    {
        var maximized = window.WindowState == WindowState.Maximized;
        _store.Update(p => p with
        {
            Width = maximized ? p.Width : window.Bounds.Width,
            Height = maximized ? p.Height : window.Bounds.Height,
            X = maximized ? p.X : window.Position.X,
            Y = maximized ? p.Y : window.Position.Y,
            State = window.WindowState.ToString(),
        });
    }
}
