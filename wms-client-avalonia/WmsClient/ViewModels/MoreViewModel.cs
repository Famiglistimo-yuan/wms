using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>「更多」面板：版本、检查更新、GitHub、服务端连通测试、主题切换。</summary>
public sealed partial class MoreViewModel : ViewModelBase
{
    private readonly AppSettings _settings;
    private readonly ApiClient _api;
    private readonly ThemeService _theme;

    public MoreViewModel(AppSettings settings, ApiClient api, ThemeService theme)
    {
        _settings = settings;
        _api = api;
        _theme = theme;
    }

    public override string Title => "更多";

    /// <summary>本程序集版本（csproj 的 Version）。</summary>
    public string Version => typeof(MoreViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public string ServerUrl => _settings.ServerUrl;
    public string GitHubUrl => _settings.GitHubUrl;
    public ThemeService Theme => _theme;

    [ObservableProperty] private string _updateStatus = "";

    /// <summary>连通状态：null 未测试，true 通，false 不通；测试中用 IsPinging 表示。</summary>
    [ObservableProperty] private bool? _isOnline;

    [ObservableProperty] private bool _isPinging;

    public bool IsIdle => IsOnline is null && !IsPinging;

    public bool IsOnlineNow => IsOnline == true;

    public bool IsOffline => IsOnline == false;

    partial void OnIsOnlineChanged(bool? value)
    {
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(IsOnlineNow));
        OnPropertyChanged(nameof(IsOffline));
    }

    partial void OnIsPingingChanged(bool value) => OnPropertyChanged(nameof(IsIdle));

    [RelayCommand]
    private async Task PingAsync()
    {
        IsPinging = true;
        IsOnline = null;
        IsOnline = await _api.PingAsync();
        IsPinging = false;
    }

    /// <summary>
    /// FR-6 在 Avalonia 版只做「检查并提示」：/api/version 下发的是 JavaFX 客户端的发布通道（jar + MD5），
    /// 对 .NET 产物不适用，这里只展示服务端发布的版本号供参考。
    /// </summary>
    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        UpdateStatus = "检查中…";
        try
        {
            var info = await _api.GetAsync<Contracts.VersionInfo>("/api/version");
            UpdateStatus = string.IsNullOrWhiteSpace(info.Version)
                ? "服务端未配置发布信息"
                : $"服务端发布通道：v{info.Version}（JavaFX 客户端）；Avalonia 版暂不走自动升级";
        }
        catch (Exception ex)
        {
            UpdateStatus = "检查失败：" + Format.Error(ex);
        }
    }

    [RelayCommand]
    private void ToggleTheme() => _theme.Toggle();

    [RelayCommand]
    private void OpenGitHub()
    {
        if (!string.IsNullOrWhiteSpace(GitHubUrl))
            Process.Start(new ProcessStartInfo(GitHubUrl) { UseShellExecute = true });
    }
}
