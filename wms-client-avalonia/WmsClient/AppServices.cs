using Microsoft.Extensions.DependencyInjection;
using WmsClient.Services;
using WmsClient.ViewModels;

namespace WmsClient;

/// <summary>DI 容器装配（App 与无头渲染测试共用）。</summary>
public static class AppServices
{
    public static IServiceCollection ConfigureServices(string[] args) => new ServiceCollection()
        .AddSingleton(AppSettings.Load(args))
        .AddSingleton<ApiClient>()
        .AddSingleton<TokenStore>()
        .AddSingleton<SessionService>()
        .AddSingleton<RsaService>()
        .AddSingleton<PreferencesStore>()
        .AddSingleton<ThemeService>()
        .AddSingleton<WindowPlacement>()
        .AddSingleton<NavigationService>()
        .AddSingleton<DialogService>()
        .AddSingleton<MainWindowViewModel>()
        .AddSingleton<ShellViewModel>()
        .AddTransient<LoginViewModel>()
        .AddTransient<HomeViewModel>()
        .AddTransient<MoreViewModel>()
        .AddTransient<PersonManageViewModel>()
        .AddTransient<PersonEditViewModel>()
        .AddTransient<MaterialManageViewModel>()
        .AddTransient<MaterialEditViewModel>()
        .AddTransient<StockInViewModel>()
        .AddTransient<StockOutViewModel>()
        .AddTransient<StockOrderQueryViewModel>()
        .AddTransient<UserManageViewModel>()
        .AddTransient<UserEditViewModel>()
        .AddTransient<ChangePasswordViewModel>()
        .AddTransient<UserGrantViewModel>()
        .AddTransient<StatsFlowViewModel>()
        .AddTransient<ReportMonthlyOrdersViewModel>()
        .AddTransient<ReportLedgerViewModel>();
}
