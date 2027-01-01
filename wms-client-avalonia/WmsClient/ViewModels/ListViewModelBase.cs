using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>进入面板时需要主动加载数据的页面（主壳创建 VM 后调用）。</summary>
public interface IPageActivatable
{
    Task ActivateAsync();
}

/// <summary>
/// 列表页基类：查询关键字、行集合、选中行、三态遮罩文案与删除流程（对应 JavaFX 各 Controller 的公共部分）。
/// 子类只需给出加载 / 删除 / 删除确认文案，以及自己的新增、修改弹窗。
/// </summary>
public abstract partial class ListViewModelBase<TRow> : ViewModelBase, IPageActivatable
    where TRow : class
{
    protected ListViewModelBase(ApiClient api, DialogService dialogs, IServiceProvider provider)
    {
        Api = api;
        Dialogs = dialogs;
        Provider = provider;
    }

    protected readonly ApiClient Api;
    protected readonly DialogService Dialogs;
    protected readonly IServiceProvider Provider;

    [ObservableProperty] private ObservableCollection<TRow> _rows = [];

    [ObservableProperty] private TRow? _selected;

    [ObservableProperty] private ListState _state = ListState.Loaded;

    [ObservableProperty] private string _statusMessage = "点击查询加载数据";

    [ObservableProperty] private string _keyword = "";

    /// <summary>遮罩文案（ListStateOverlay 绑定）。</summary>
    public string Placeholder => State switch
    {
        ListState.Loading => "加载中…",
        ListState.Failed => StatusMessage,
        ListState.Empty => EmptyText,
        _ => "",
    };

    /// <summary>实体名（「人员」「物料」），用于空态文案。</summary>
    protected abstract string EntityName { get; }

    protected virtual string EmptyText =>
        string.IsNullOrEmpty(Keyword) ? $"暂无{EntityName}记录" : $"没有匹配「{Keyword.Trim()}」的记录";

    /// <summary>查询参数：有关键字带 keyword，服务端按单字 / 模糊匹配。</summary>
    protected IDictionary<string, string?>? Query =>
        string.IsNullOrEmpty(Keyword) ? null : new Dictionary<string, string?> { ["keyword"] = Keyword.Trim() };

    partial void OnStateChanged(ListState value) => OnPropertyChanged(nameof(Placeholder));

    partial void OnKeywordChanged(string value) => OnPropertyChanged(nameof(Placeholder));

    partial void OnSelectedChanged(TRow? value)
    {
        DeleteCommand.NotifyCanExecuteChanged();
        OnSelectionChanged(value);
    }

    /// <summary>选中行变化时子类刷新自己的按钮状态。</summary>
    protected virtual void OnSelectionChanged(TRow? value) { }

    /// <summary>进入面板即加载。</summary>
    public Task ActivateAsync() => LoadAsync();

    /// <summary>查询 / 刷新。异步命令执行期间按钮自动禁用，天然防连点。</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        State = ListState.Loading;
        try
        {
            Rows = new ObservableCollection<TRow>(await LoadCoreAsync());
            State = Rows.Count == 0 ? ListState.Empty : ListState.Loaded;
            StatusMessage = $"共 {Rows.Count} 条" + (string.IsNullOrEmpty(Keyword) ? "" : $"（关键字「{Keyword.Trim()}」）");
        }
        catch (Exception ex)
        {
            State = ListState.Failed;
            StatusMessage = "加载失败：" + Format.Error(ex);
        }
    }

    protected abstract Task<IEnumerable<TRow>> LoadCoreAsync();

    private bool HasSelection() => Selected is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    protected async Task DeleteAsync()
    {
        if (Selected is not { } row) return;
        if (DeleteBlockReason(row) is { } reason)
        {
            await Dialogs.WarnAsync(reason);
            return;
        }
        if (!await Dialogs.ConfirmAsync(DeleteConfirmText(row), "删除确认")) return;
        try
        {
            await DeleteCoreAsync(row);
            Rows.Remove(row);
            Selected = null;
            StatusMessage = "已删除";
        }
        catch (Exception ex)
        {
            await Dialogs.ErrorAsync("删除失败：" + Format.Error(ex));
        }
    }

    protected abstract Task DeleteCoreAsync(TRow row);

    protected abstract string DeleteConfirmText(TRow row);

    /// <summary>删除前置拦截（如系统管理员不可删）；返回非空文案则提示并中止。</summary>
    protected virtual string? DeleteBlockReason(TRow row) => null;
}
