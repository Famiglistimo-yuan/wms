using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>主界面首页：问候 + 各功能快捷入口（由主壳注入，与侧栏共用权限显隐）。</summary>
public sealed partial class HomeViewModel : ViewModelBase
{
    private readonly SessionService _session;

    public HomeViewModel(SessionService session) => _session = session;

    public override string Title => "首页";

    [ObservableProperty] private ObservableCollection<MenuItemViewModel> _quickLinks = [];

    public string Greeting
    {
        get
        {
            var hour = DateTime.Now.Hour;
            var part = hour < 6 ? "夜深了" : hour < 12 ? "早上好" : hour < 18 ? "下午好" : "晚上好";
            return $"{part}，{_session.DisplayName}";
        }
    }

    public string Today => DateTime.Now.ToString("M 月 d 日 dddd", CultureInfo.CurrentCulture);
}
