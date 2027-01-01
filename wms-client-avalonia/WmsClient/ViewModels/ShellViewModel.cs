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

    public ShellViewModel(SessionService session, NavigationService nav, DialogService dialogs, IServiceProvider provider)
    {
        _session = session;
        _nav = nav;
        _dialogs = dialogs;
        _provider = provider;

        Menu = BuildMenu();
        _session.Changed += OnSessionChanged;
    }

    public override string Title => "仓库管理系统";

    public ObservableCollection<MenuItemViewModel> Menu { get; }

    /// <summary>内容区当前面板。</summary>
    [ObservableProperty] private ViewModelBase? _currentPage;

    [ObservableProperty] private string _currentTitle = "首页";

    [ObservableProperty] private bool _isMenuOpen = true;

    public string DisplayName => _session.DisplayName;

    /// <summary>进入主壳：回首页、刷新用户名、按最新权限集重算菜单显隐。</summary>
    public void Activate()
    {
        ShowHome();
        OnPropertyChanged(nameof(DisplayName));
        ApplyPermissions();
    }

    partial void OnCurrentPageChanged(ViewModelBase? value) => CurrentTitle = value?.Title ?? "";

    private ObservableCollection<MenuItemViewModel> BuildMenu()
    {
        return
        [
            MenuItemViewModel.Item("首页", ShowHome),
            MenuItemViewModel.Section("档案管理"),
            MenuItemViewModel.Item("人员档案管理",
                () => OpenPanel<PersonManageViewModel>(), "menu.person.view", "menu.person.add", "menu.person.edit", "menu.person.delete"),
            MenuItemViewModel.Item("物料档案管理",
                () => OpenPanel<MaterialManageViewModel>(), "menu.material.view", "menu.material.add", "menu.material.edit", "menu.material.delete"),
            MenuItemViewModel.Section("进出仓"),
            MenuItemViewModel.Item("进仓录入", () => OpenPanel<StockInViewModel>(), "menu.stock.in"),
            MenuItemViewModel.Item("出仓录入", () => OpenPanel<StockOutViewModel>(), "menu.stock.out"),
            MenuItemViewModel.Item("单据查询", () => OpenPanel<StockOrderQueryViewModel>(), "menu.stock.query"),
            MenuItemViewModel.Section("统计报表"),
            MenuItemViewModel.Item("物料流量统计", () => OpenPanel<StatsFlowViewModel>(), "menu.stats.flow"),
            MenuItemViewModel.Item("月度进出仓单", () => OpenPanel<ReportMonthlyOrdersViewModel>(), "menu.stats.monthly"),
            MenuItemViewModel.Item("仓库账本", () => OpenPanel<ReportLedgerViewModel>(), "menu.stats.ledger"),
            MenuItemViewModel.Section("系统管理"),
            MenuItemViewModel.Item("用户管理", () => OpenPanel<UserManageViewModel>(), "menu.auth.user"),
            MenuItemViewModel.Item("用户授权", () => OpenPanel<UserGrantViewModel>(), "menu.auth.grant"),
        ];
    }

    /// <summary>切换到子程序面板：每次新建 VM，并让需要数据的页面立即加载（ADR-007 统一导航入口）。</summary>
    private void OpenPanel<TPanel>() where TPanel : ViewModelBase
    {
        var page = _provider.GetRequiredService<TPanel>();
        CurrentPage = page;
        if (page is IPageActivatable activatable)
            _ = activatable.ActivateAsync();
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
        ApplyPermissions();
    }

    private void ShowHome() => CurrentPage = _provider.GetRequiredService<HomeViewModel>();

    [RelayCommand] private void ToggleMenu() => IsMenuOpen = !IsMenuOpen;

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
