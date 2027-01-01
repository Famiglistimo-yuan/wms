using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>主窗口 VM：顶层页面（登录页 / 主壳）由 NavigationService 持有，窗口只负责渲染。</summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(NavigationService navigation) => Navigation = navigation;

    public NavigationService Navigation { get; }
}
