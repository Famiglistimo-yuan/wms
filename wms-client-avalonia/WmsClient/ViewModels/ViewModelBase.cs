using CommunityToolkit.Mvvm.ComponentModel;

namespace WmsClient.ViewModels;

/// <summary>所有 ViewModel 的基类。Title 供主壳顶栏显示当前页面名。</summary>
public abstract class ViewModelBase : ObservableObject
{
    public virtual string Title => "";
}
