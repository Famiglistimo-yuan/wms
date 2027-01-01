using CommunityToolkit.Mvvm.ComponentModel;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>主界面首页：问候与入口提示。</summary>
public sealed class HomeViewModel : ViewModelBase
{
    private readonly SessionService _session;

    public HomeViewModel(SessionService session) => _session = session;

    public override string Title => "首页";

    public string Greeting
    {
        get
        {
            var hour = DateTime.Now.Hour;
            var part = hour < 6 ? "夜深了" : hour < 12 ? "早上好" : hour < 18 ? "下午好" : "晚上好";
            return $"{part}，{_session.DisplayName}";
        }
    }
}
