using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WmsClient.Services;

/// <summary>
/// 主题（对应 JavaFX 版 ThemeManager）：Light / Dark 两档，偏好经 PreferencesStore 落盘。
/// Avalonia 支持运行时切换，不像 JavaFX 版需要重启。未设置时跟随系统（Default）。
/// </summary>
public sealed partial class ThemeService : ObservableObject
{
    private readonly PreferencesStore _store;

    public ThemeService(PreferencesStore store) => _store = store;

    /// <summary>当前主题变体；Default 表示跟随系统。</summary>
    [ObservableProperty] private ThemeVariant _variant = ThemeVariant.Default;

    public bool IsDark => Variant == ThemeVariant.Dark;

    /// <summary>切换按钮文案。</summary>
    public string ToggleLabel => IsDark ? "切换浅色主题" : "切换深色主题";

    /// <summary>启动时读取偏好并应用到应用。</summary>
    public void Initialize()
    {
        var saved = _store.Load().Theme?.ToLowerInvariant() switch
        {
            "light" => ThemeVariant.Light,
            "dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
        if (saved != ThemeVariant.Default)
            Variant = saved;   // 触发 OnVariantChanged 应用并落盘
        else
            Application.Current!.RequestedThemeVariant = Variant;
    }

    /// <summary>浅色 ↔ 深色互切；跟随系统状态下首次切换进深色。</summary>
    public void Toggle() => Variant = IsDark ? ThemeVariant.Light : ThemeVariant.Dark;

    partial void OnVariantChanged(ThemeVariant value)
    {
        if (Application.Current is { } app) app.RequestedThemeVariant = value;
        OnPropertyChanged(nameof(IsDark));
        OnPropertyChanged(nameof(ToggleLabel));
        _store.Update(p => p with { Theme = value.ToString() });
    }
}
