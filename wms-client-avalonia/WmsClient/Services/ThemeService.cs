using System.Text.Json;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WmsClient.Services;

/// <summary>
/// 主题（对应 JavaFX 版 ThemeManager）：Light / Dark 两档，偏好落在用户应用数据目录 WMS/preferences.json。
/// Avalonia 支持运行时切换，不像 JavaFX 版需要重启。未设置时跟随系统（Default）。
/// </summary>
public sealed partial class ThemeService : ObservableObject
{
    private static readonly string PrefDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WMS");
    private static readonly string PrefFile = Path.Combine(PrefDir, "preferences.json");

    private sealed record Preferences(string? Theme);

    /// <summary>当前主题变体；Default 表示跟随系统。</summary>
    [ObservableProperty] private ThemeVariant _variant = ThemeVariant.Default;

    public bool IsDark => Variant == ThemeVariant.Dark;

    /// <summary>切换按钮文案。</summary>
    public string ToggleLabel => IsDark ? "切换浅色主题" : "切换深色主题";

    /// <summary>启动时读取偏好并应用到应用。</summary>
    public void Initialize()
    {
        try
        {
            if (File.Exists(PrefFile))
            {
                var pref = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PrefFile));
                var saved = pref?.Theme?.ToLowerInvariant() switch
                {
                    "light" => ThemeVariant.Light,
                    "dark" => ThemeVariant.Dark,
                    _ => ThemeVariant.Default,
                };
                if (saved != ThemeVariant.Default)
                    Variant = saved;   // 触发 OnVariantChanged 应用并落盘
            }
        }
        catch
        {
            // 偏好损坏则按默认
        }
        Application.Current!.RequestedThemeVariant = Variant;
    }

    /// <summary>浅色 ↔ 深色互切；跟随系统状态下首次切换进深色。</summary>
    public void Toggle()
    {
        Variant = IsDark ? ThemeVariant.Light : ThemeVariant.Dark;
        OnPropertyChanged(nameof(ToggleLabel));
    }

    partial void OnVariantChanged(ThemeVariant value)
    {
        if (Application.Current is { } app) app.RequestedThemeVariant = value;
        OnPropertyChanged(nameof(ToggleLabel));
        try
        {
            Directory.CreateDirectory(PrefDir);
            File.WriteAllText(PrefFile, JsonSerializer.Serialize(new Preferences(value.ToString())));
        }
        catch
        {
            // 落盘失败只影响下次启动的初始主题
        }
    }
}
