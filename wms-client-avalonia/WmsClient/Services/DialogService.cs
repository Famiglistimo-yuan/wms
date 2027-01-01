using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using WmsClient.Dialogs;
using WmsClient.ViewModels;

namespace WmsClient.Services;

public enum MessageKind
{
    Info,
    Success,
    Warning,
    Error,
}

/// <summary>
/// 对话框入口（替代 JavaFX 版 Alerts 的 confirm / error / info / warn）。
/// 所有弹窗以主窗口为 owner；没有主窗口时静默返回默认值，不会抛异常打断调用方。
/// </summary>
public sealed class DialogService
{
    private static Window? Owner =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public async Task InfoAsync(string message, string title = "提示") =>
        await ShowAsync(message, title, MessageKind.Info, confirm: false);

    public async Task SuccessAsync(string message, string title = "成功") =>
        await ShowAsync(message, title, MessageKind.Success, confirm: false);

    public async Task WarnAsync(string message, string title = "注意") =>
        await ShowAsync(message, title, MessageKind.Warning, confirm: false);

    public async Task ErrorAsync(string message, string title = "错误") =>
        await ShowAsync(message, title, MessageKind.Error, confirm: false);

    /// <summary>确认框：true 表示用户点了「确定」。</summary>
    public async Task<bool> ConfirmAsync(string message, string title = "请确认") =>
        await ShowAsync(message, title, MessageKind.Info, confirm: true) == true;

    /// <summary>模态窗口（VM 作 DataContext）；窗口以 Close(result) 关闭时返回该值，直接关闭返回 null。</summary>
    public async Task<bool?> ShowDialogAsync<TWindow>(ViewModelBase? viewModel) where TWindow : Window, new()
    {
        if (Owner is not { } owner) return null;
        var window = new TWindow { DataContext = viewModel };
        return await window.ShowDialog<bool?>(owner);
    }

    /// <summary>非模态窗口（如「更多」面板），不等待。</summary>
    public void ShowWindow<TWindow>(ViewModelBase? viewModel) where TWindow : Window, new()
    {
        if (Owner is not { } owner) return;
        var window = new TWindow { DataContext = viewModel };
        window.Show(owner);
    }

    /// <summary>
    /// 导出报表：弹保存对话框写入字节（FR-5）。返回状态文案「已导出：路径」/「已取消保存」；写盘失败抛出。
    /// </summary>
    public async Task<string> SaveBytesAsync(string suggestedName, string extension, byte[] bytes)
    {
        if (Owner is not { } owner) return "没有可用窗口";
        var type = new FilePickerFileType(extension.TrimStart('.').ToUpperInvariant() + " 文件") { Patterns = ["*" + extension] };
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = suggestedName,
            DefaultExtension = extension,
            FileTypeChoices = [type],
        });
        if (file is null) return "已取消保存";
        await using (var stream = await file.OpenWriteAsync())
            await stream.WriteAsync(bytes);
        return $"已导出：{file.Path.LocalPath}";
    }

    private async Task<bool?> ShowAsync(string message, string title, MessageKind kind, bool confirm)
    {
        if (Owner is not { } owner) return null;
        var dialog = new MessageDialog { DataContext = new MessageDialogViewModel(title, message, kind, confirm) };
        return await dialog.ShowDialog<bool?>(owner);
    }
}
