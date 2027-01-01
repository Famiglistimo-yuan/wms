using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Services;
using WmsClient.ViewModels;
using WmsClient.Views;

namespace WmsClient;

/// <summary>
/// 应用入口（对应 JavaFX 版 App.start）：组装 DI 容器、初始化主题、注册 401 统一回调、
/// 恢复登录态或进登录页、预热 RSA 公钥。容器装配见 AppServices。
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _provider;

    public override void Initialize()
    {
        // 界面文化固定为中文：日期控件的月份、星期等随之本地化（数字与日期的序列化在代码里显式用 InvariantCulture，不受影响）
        var zh = CultureInfo.GetCultureInfo("zh-CN");
        CultureInfo.DefaultThreadCurrentCulture = zh;
        CultureInfo.DefaultThreadCurrentUICulture = zh;
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var provider = AppServices.ConfigureServices(desktop.Args ?? []).BuildServiceProvider();
            _provider = provider;

            var theme = provider.GetRequiredService<ThemeService>();
            var session = provider.GetRequiredService<SessionService>();
            var api = provider.GetRequiredService<ApiClient>();
            var nav = provider.GetRequiredService<NavigationService>();
            var dialogs = provider.GetRequiredService<DialogService>();

            theme.Initialize();

            // 401 统一回调：任何业务接口返回 401 → 清态回登录页。
            // 未登录态的 401 属于登录失败（口令错误），由登录页自己提示。
            api.Unauthorized += () => Dispatcher.UIThread.Post(() =>
            {
                if (!session.IsLoggedIn) return;
                session.Clear();
                nav.ReturnToLogin();
            });

            // UI 线程未处理异常：弹窗而不是直接崩溃
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                _ = dialogs.ErrorAsync(e.Exception.Message, "未处理的异常");
            };

            var placement = provider.GetRequiredService<WindowPlacement>();
            desktop.MainWindow = new MainWindow { DataContext = provider.GetRequiredService<MainWindowViewModel>() };
            placement.Apply(desktop.MainWindow);
            desktop.MainWindow.Closing += (_, _) => placement.Save(desktop.MainWindow);
            desktop.Exit += (_, _) => provider.Dispose();

            // 登录态恢复：有存档先进主界面，再后台校验 /api/auth/me 刷新权限集
            if (session.TryRestore())
            {
                nav.GoToShell();
                _ = session.RefreshFromServerAsync();
            }
            else
            {
                nav.GoToLogin();
            }

            // RSA 公钥预热：失败静默，登录时会再拉
            _ = PrewarmRsaAsync(provider.GetRequiredService<RsaService>());
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task PrewarmRsaAsync(RsaService rsa)
    {
        try
        {
            await rsa.RefreshAsync();
        }
        catch
        {
            // 服务端未启动 / 网络不通：保持静默
        }
    }
}
