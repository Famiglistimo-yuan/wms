using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.ViewModels;

namespace WmsClient.Services;

/// <summary>
/// 顶层导航（对应 JavaFX 版 App.showLogin / showMain 的场景切换）：
/// CurrentPage 由 MainWindow 的 ContentControl 经 ViewLocator 渲染，每次切换都新建 VM 保证数据新鲜。
/// </summary>
public sealed partial class NavigationService : ObservableObject
{
    private readonly IServiceProvider _provider;

    public NavigationService(IServiceProvider provider) => _provider = provider;

    /// <summary>当前顶层页面：LoginViewModel 或 ShellViewModel。</summary>
    [ObservableProperty] private ViewModelBase? _currentPage;

    /// <summary>登录页；有存档会话时调用方随后异步校验。</summary>
    public void GoToLogin() => CurrentPage = _provider.GetRequiredService<LoginViewModel>();

    /// <summary>主界面（侧栏菜单 + 面板区）；主壳是单例，每次进入重置到首页并重算权限。</summary>
    public void GoToShell()
    {
        var shell = _provider.GetRequiredService<ShellViewModel>();
        shell.Activate();
        CurrentPage = shell;
    }

    /// <summary>会话已失效时的统一回登录入口（供 ApiClient 401 回调、注销等复用）。</summary>
    public void ReturnToLogin()
    {
        if (CurrentPage is LoginViewModel) return;
        GoToLogin();
    }
}
