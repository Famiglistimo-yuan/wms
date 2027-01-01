using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Dialogs;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>单据表格行：OrderVO 包装，附加展示格式。</summary>
public sealed class OrderRow(OrderVO vo)
{
    public OrderVO Vo { get; } = vo;

    public long Id => Vo.Id;
    public string OrderNo => Vo.OrderNo ?? "";
    public bool IsInbound => Vo.OrderType == "IN";
    public string TypeLabel => IsInbound ? "进仓" : "出仓";
    public string OrderDate => Vo.OrderDate ?? "";
    public string OperatorName => Vo.OperatorName ?? "";
    public string HandlerName => Vo.HandlerName ?? "";
    public long ItemCount => Vo.ItemCount;
    public string TotalQuantity => Format.Decimal(Vo.TotalQuantity);
    public string Remark => Vo.Remark ?? "";
}

/// <summary>
/// 进出仓单查询（FR-2-11）：日期区间 / 物料 / 操作人 / 备注子串 / 类型，分页走服务端；双击行看明细。
/// GET /api/stock/orders、GET /api/stock/orders/{id}。
/// </summary>
public sealed partial class StockOrderQueryViewModel : ViewModelBase, IPageActivatable
{
    private readonly ApiClient _api;
    private readonly DialogService _dialogs;

    public StockOrderQueryViewModel(ApiClient api, DialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        Pager.Changed += () => LoadPageAsync();
    }

    public string[] TypeOptions { get; } = ["全部", "进仓", "出仓"];

    public override string Title => "单据查询";

    public Pager Pager { get; } = new();

    [ObservableProperty] private string _typeLabel = "全部";
    [ObservableProperty] private string _material = "";
    [ObservableProperty] private string _operator = "";
    [ObservableProperty] private string _remark = "";
    [ObservableProperty] private DateTimeOffset? _dateFrom;
    [ObservableProperty] private DateTimeOffset? _dateTo;
    [ObservableProperty] private ObservableCollection<OrderRow> _rows = [];
    [ObservableProperty] private OrderRow? _selected;
    [ObservableProperty] private ListState _state = ListState.Loaded;
    [ObservableProperty] private string _statusMessage = "点击查询加载数据";

    public string Placeholder => State switch
    {
        ListState.Loading => "加载中…",
        ListState.Failed => StatusMessage,
        ListState.Empty => "没有符合条件的单据",
        _ => "",
    };

    partial void OnStateChanged(ListState value) => OnPropertyChanged(nameof(Placeholder));

    public Task ActivateAsync()
    {
        Pager.Page = 1;
        return LoadPageAsync();
    }

    /// <summary>按当前条件查询（回到第 1 页）。</summary>
    [RelayCommand]
    public async Task SearchAsync()
    {
        Pager.Page = 1;
        await LoadPageAsync();
    }

    private async Task LoadPageAsync()
    {
        State = ListState.Loading;
        var query = new Dictionary<string, string?>
        {
            ["orderType"] = TypeLabel switch { "进仓" => "IN", "出仓" => "OUT", _ => null },
            ["material"] = Material.Trim(),
            ["operator"] = Operator.Trim(),
            ["remark"] = Remark.Trim(),
            ["dateFrom"] = DateFrom?.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["dateTo"] = DateTo?.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["page"] = Pager.Page.ToString(),
            ["size"] = Pager.PageSize.ToString(),
        };
        try
        {
            var page = await _api.GetPageAsync<OrderVO>("/api/stock/orders", query);
            // 服务端回传的 page 是实际生效页，以此为准（总页数缩小时自动贴边）
            Pager.Total = page.Total;
            if (page.Page != Pager.Page)
            {
                Pager.Page = (int)page.Page;
                await LoadPageAsync();
                return;
            }
            Rows = new ObservableCollection<OrderRow>(page.Records.Select(v => new OrderRow(v)));
            State = Rows.Count == 0 ? ListState.Empty : ListState.Loaded;
            StatusMessage = $"共 {page.Total} 张单据";
        }
        catch (Exception ex)
        {
            State = ListState.Failed;
            StatusMessage = "加载失败：" + Format.Error(ex);
        }
    }

    [RelayCommand]
    private async Task ResetAsync()
    {
        TypeLabel = "全部";
        Material = "";
        Operator = "";
        Remark = "";
        DateFrom = null;
        DateTo = null;
        await SearchAsync();
    }

    private bool HasSelection() => Selected is not null;

    partial void OnSelectedChanged(OrderRow? value) => DetailCommand.NotifyCanExecuteChanged();

    /// <summary>单据详情弹窗（主表信息 + 明细列表）。</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DetailAsync()
    {
        if (Selected is not { } row) return;
        try
        {
            var detail = await _api.GetAsync<OrderDetailVO>($"/api/stock/orders/{row.Id}");
            await _dialogs.ShowDialogAsync<OrderDetailDialog>(new OrderDetailViewModel(detail));
        }
        catch (Exception ex)
        {
            await _dialogs.ErrorAsync("详情加载失败：" + Format.Error(ex));
        }
    }
}
