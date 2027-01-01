using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Dialogs;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>
/// 主壳（对应 JavaFX 版 MenuScene 抽屉 + App.showPanel）：左侧菜单按权限码显隐（FR-4-4），
/// 内容区每次进入都新建面板 VM 保证数据新鲜（ADR-007 约定保留）。
/// 单例：每次登录由 NavigationService.GoToShell 调 Activate() 重置到首页并重算权限。
/// </summary>
public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly SessionService _session;
    private readonly NavigationService _nav;
    private readonly DialogService _dialogs;
    private readonly IServiceProvider _provider;

    public ShellViewModel(SessionService session, NavigationService nav, DialogService dialogs,
        ThemeService theme, IServiceProvider provider)
    {
        _session = session;
        _nav = nav;
        _dialogs = dialogs;
        _provider = provider;
        Theme = theme;

        Menu = BuildMenu();
        // 首页快捷入口 = 侧栏里除「首页」外的全部面板入口（同一份 VM，权限显隐同步）
        QuickLinks = new ObservableCollection<MenuItemViewModel>(Menu.Where(i => !i.IsSection && i.IconKey != "Icon.Home"));
        _session.Changed += OnSessionChanged;
    }

    public override string Title => "仓库管理系统";

    public ObservableCollection<MenuItemViewModel> Menu { get; }

    /// <summary>首页快捷入口。</summary>
    public ObservableCollection<MenuItemViewModel> QuickLinks { get; }

    public ThemeService Theme { get; }

    /// <summary>内容区当前面板。</summary>
    [ObservableProperty] private ViewModelBase? _currentPage;

    [ObservableProperty] private string _currentTitle = "首页";

    [ObservableProperty] private bool _isMenuOpen = true;

    /// <summary>用户名下的小字（登录账号）。</summary>
    [ObservableProperty] private string _userCaption = "";

    public string DisplayName => _session.DisplayName;

    /// <summary>头像缩写：真实姓名 / 用户名的首字。</summary>
    public string AvatarText => DisplayName.Length > 0 ? DisplayName[..1] : "?";

    /// <summary>进入主壳：回首页、刷新用户名、按最新权限集重算菜单显隐。</summary>
    public void Activate()
    {
        UserCaption = _session.Current?.Username is { } name && name != DisplayName ? $"账号 {name}" : "已登录";
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(AvatarText));
        ApplyPermissions();
        ShowHome(Menu[0]);
    }

    partial void OnCurrentPageChanged(ViewModelBase? value) => CurrentTitle = value?.Title ?? "";

    private ObservableCollection<MenuItemViewModel> BuildMenu()
    {
        return
        [
            MenuItemViewModel.Item("首页", "Icon.Home", self => ShowHome(self)),
            MenuItemViewModel.Section("档案管理"),
            MenuItemViewModel.Item("人员档案管理", "Icon.Users", self => OpenPanel<PersonManageViewModel>(self),
                "menu.person.view", "menu.person.add", "menu.person.edit", "menu.person.delete"),
            MenuItemViewModel.Item("物料档案管理", "Icon.Package", self => OpenPanel<MaterialManageViewModel>(self),
                "menu.material.view", "menu.material.add", "menu.material.edit", "menu.material.delete"),
            MenuItemViewModel.Section("进出仓"),
            MenuItemViewModel.Item("进仓录入", "Icon.StockIn", self => OpenPanel<StockInViewModel>(self), "menu.stock.in"),
            MenuItemViewModel.Item("出仓录入", "Icon.StockOut", self => OpenPanel<StockOutViewModel>(self), "menu.stock.out"),
            MenuItemViewModel.Item("单据查询", "Icon.Receipt", self => OpenPanel<StockOrderQueryViewModel>(self), "menu.stock.query"),
            MenuItemViewModel.Section("统计报表"),
            MenuItemViewModel.Item("物料流量统计", "Icon.Chart", self => OpenPanel<StatsFlowViewModel>(self), "menu.stats.flow"),
            MenuItemViewModel.Item("月度进出仓单", "Icon.Sheet", self => OpenPanel<ReportMonthlyOrdersViewModel>(self), "menu.stats.monthly"),
            MenuItemViewModel.Item("仓库账本", "Icon.Book", self => OpenPanel<ReportLedgerViewModel>(self), "menu.stats.ledger"),
            MenuItemViewModel.Section("系统管理"),
            MenuItemViewModel.Item("用户管理", "Icon.User", self => OpenPanel<UserManageViewModel>(self), "menu.auth.user"),
            MenuItemViewModel.Item("用户授权", "Icon.Shield", self => OpenPanel<UserGrantViewModel>(self), "menu.auth.grant"),
        ];
    }

    /// <summary>标记当前激活的菜单项（首页 / 侧栏 / 快捷入口共用同一判定）。</summary>
    private void SetActive(MenuItemViewModel? active)
    {
        foreach (var item in Menu) item.IsActive = ReferenceEquals(item, active);
    }

    /// <summary>切换到子程序面板：每次新建 VM，并让需要数据的页面立即加载（ADR-007 统一导航入口）。</summary>
    private void OpenPanel<TPanel>(MenuItemViewModel item) where TPanel : ViewModelBase
    {
        SetActive(item);
        var page = _provider.GetRequiredService<TPanel>();
        CurrentPage = page;
        if (page is IPageActivatable activatable)
            _ = activatable.ActivateAsync();
    }

    private void ShowHome(MenuItemViewModel item)
    {
        SetActive(item);
        var home = _provider.GetRequiredService<HomeViewModel>();
        home.QuickLinks = QuickLinks;
        CurrentPage = home;
    }

    /// <summary>FR-4-4：无权限码的条目恒可见；有的任一命中即可见。</summary>
    private void ApplyPermissions()
    {
        foreach (var item in Menu)
        {
            if (item.IsSection) continue;
            item.IsVisible = item.PermissionCodes.Length == 0
                             || _session.HasAnyPermission(item.PermissionCodes);
        }
    }

    private void OnSessionChanged()
    {
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(AvatarText));
        ApplyPermissions();
    }

    [RelayCommand] private void ToggleMenu() => IsMenuOpen = !IsMenuOpen;

    [RelayCommand] private void ToggleTheme() => Theme.Toggle();

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (!await _dialogs.ConfirmAsync("确定退出登录吗？", "退出登录")) return;
        _session.Clear();
        _nav.GoToLogin();
    }

    [RelayCommand]
    private void More() => _dialogs.ShowWindow<MoreWindow>(_provider.GetRequiredService<MoreViewModel>());
}
