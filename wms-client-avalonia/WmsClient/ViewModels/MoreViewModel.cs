using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>「更多」面板：版本、GitHub、服务端连通测试、主题切换。</summary>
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

    [ObservableProperty] private string _pingStatus = "未测试";

    [RelayCommand]
    private async Task PingAsync()
    {
        PingStatus = "测试中…";
        PingStatus = await _api.PingAsync() ? "连通" : "不通";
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
