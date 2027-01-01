using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WmsClient.ViewModels;

/// <summary>
/// 侧栏菜单条目：分组标题或面板入口。面板入口带图标与权限码集合（任一命中即可见，FR-4-4），
/// 显隐由 ShellViewModel 在会话变化时统一重算；IsActive 标记当前所在面板。
/// </summary>
public sealed partial class MenuItemViewModel : ObservableObject
{
    private MenuItemViewModel(string title)
    {
        Title = title;
    }

    /// <summary>分组标题（如「档案管理」）。</summary>
    public static MenuItemViewModel Section(string title) => new(title) { IsSection = true };

    /// <summary>面板入口；open 收条文目自身，由主壳负责创建面板 VM、切换内容区并标记激活。</summary>
    public static MenuItemViewModel Item(string title, string iconKey, Action<MenuItemViewModel> open,
        params string[] permissionCodes)
        => new(title) { IconKey = iconKey, Open = open, PermissionCodes = permissionCodes };

    public string Title { get; }
    public string IconKey { get; private init; } = "";
    public bool IsSection { get; private init; }
    public Action<MenuItemViewModel>? Open { get; private init; }
    public string[] PermissionCodes { get; private init; } = [];

    private Geometry? _icon;

    /// <summary>图标几何，首次访问时从应用资源（Themes/Icons.axaml）取。</summary>
    public Geometry? Icon
    {
        get
        {
            if (_icon is not null || string.IsNullOrEmpty(IconKey)) return _icon;
            if (Application.Current is { } app
                && app.TryGetResource(IconKey, app.ActualThemeVariant, out var value)
                && value is Geometry geometry)
            {
                _icon = geometry;
            }
            return _icon;
        }
    }

    [ObservableProperty] private bool _isVisible = true;

    [ObservableProperty] private bool _isActive;

    [RelayCommand] private void OpenItem() => Open?.Invoke(this);
}
