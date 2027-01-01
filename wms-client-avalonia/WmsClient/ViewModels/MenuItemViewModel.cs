using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WmsClient.ViewModels;

/// <summary>
/// 侧栏菜单条目：分组标题或面板入口。面板入口带权限码集合（任一命中即可见，FR-4-4），
/// 显隐由 ShellViewModel 在会话变化时统一重算。
/// </summary>
public sealed partial class MenuItemViewModel : ObservableObject
{
    private MenuItemViewModel(string title)
    {
        Title = title;
    }

    /// <summary>分组标题（如「档案管理」）。</summary>
    public static MenuItemViewModel Section(string title) => new(title) { IsSection = true };

    /// <summary>面板入口；open 由主壳注入，负责创建面板 VM 并切换内容区。</summary>
    public static MenuItemViewModel Item(string title, Action open, params string[] permissionCodes)
        => new(title) { Open = open, PermissionCodes = permissionCodes };

    public string Title { get; }
    public bool IsSection { get; private init; }
    public Action? Open { get; private init; }
    public string[] PermissionCodes { get; private init; } = [];

    [ObservableProperty] private bool _isVisible = true;

    [RelayCommand] private void OpenItem() => Open?.Invoke();
}
