using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>
/// 进仓 / 出仓录入共用逻辑（FR-2 / FR-3）：左侧勾选物料填数量，右侧「当前单据」面板汇总后 POST /api/stock/orders。
/// 物料列表复用 /api/materials 并本地分页；跨页勾选与数量按物料 id 保留；
/// 事务 / 乐观锁在服务端存储过程内，出库前端只做库存预校验改善体验。
/// </summary>
public abstract partial class StockIoViewModel : ViewModelBase, IPageActivatable
{
    protected StockIoViewModel(bool inbound, ApiClient api, DialogService dialogs)
    {
        Inbound = inbound;
        Api = api;
        Dialogs = dialogs;
        _orderDate = DateTimeOffset.Now.Date;
        Pager.Changed += OnPagerChangedAsync;
    }

    protected readonly bool Inbound;
    protected readonly ApiClient Api;
    protected readonly DialogService Dialogs;

    /// <summary>全量物料行（勾选 / 数量跨页保留的来源）。</summary>
    private List<StockIoRow> _all = [];

    public override string Title => Inbound ? "进仓录入" : "出仓录入";

    public string SubmitLabel => Inbound ? "确认进仓" : "确认出仓";

    public string QuantityHeader => Inbound ? "进仓数量" : "出仓数量";

    public string ModeLabel => Inbound ? "进仓" : "出仓";

    public Pager Pager { get; } = new();

    [ObservableProperty] private string _keyword = "";

    [ObservableProperty] private ObservableCollection<StockIoRow> _rows = [];

    [ObservableProperty] private ListState _state = ListState.Loaded;

    [ObservableProperty] private string _statusMessage = "点击查询加载物料";

    /// <summary>右侧「当前单据」的明细：勾选的行（跨页）。</summary>
    public ObservableCollection<StockIoRow> SelectedRows { get; } = [];

    [ObservableProperty] private string _summaryText = "0";

    [ObservableProperty] private string _warningText = "";

    [ObservableProperty] private int _selectedCount;

    public bool HasNoSelection => SelectedCount == 0;

    public bool HasWarning => !string.IsNullOrEmpty(WarningText);

    partial void OnSelectedCountChanged(int value) => OnPropertyChanged(nameof(HasNoSelection));

    partial void OnWarningTextChanged(string value) => OnPropertyChanged(nameof(HasWarning));

    [ObservableProperty] private ObservableCollection<PersonOptionVO> _handlers = [];

    [ObservableProperty] private PersonOptionVO? _selectedHandler;

    [ObservableProperty] private DateTimeOffset? _orderDate;

    [ObservableProperty] private string _remark = "";

    public string Placeholder => State switch
    {
        ListState.Loading => "加载中…",
        ListState.Failed => StatusMessage,
        ListState.Empty => string.IsNullOrEmpty(Keyword) ? "暂无物料" : $"没有匹配「{Keyword.Trim()}」的物料",
        _ => "",
    };

    partial void OnStateChanged(ListState value) => OnPropertyChanged(nameof(Placeholder));

    public Task ActivateAsync() => ReloadAsync();

    [RelayCommand]
    public async Task ReloadAsync()
    {
        State = ListState.Loading;
        try
        {
            var query = string.IsNullOrEmpty(Keyword) ? null
                : new Dictionary<string, string?> { ["keyword"] = Keyword.Trim() };
            var fresh = (await Api.GetListAsync<MaterialVO>("/api/materials", query)).Select(v => new StockIoRow(v)).ToList();

            // 按物料 id 回填旧行的勾选 / 数量（跨页），换页 / 筛选 / 刷新不丢已填内容
            var oldById = _all.Where(r => r.IsSelected || !string.IsNullOrWhiteSpace(r.QuantityText))
                              .ToDictionary(r => r.Id);
            foreach (var row in fresh)
            {
                if (oldById.TryGetValue(row.Id, out var old))
                {
                    row.IsSelected = old.IsSelected;
                    row.QuantityText = old.QuantityText;
                }
                row.SelectionChanged += OnRowSelectionChanged;
                row.QuantityChanged += OnRowQuantityChanged;
            }
            _all = fresh;
            // 明细列表改用新行对象（旧对象属于上一批数据）
            SelectedRows.Clear();
            foreach (var row in _all.Where(r => r.IsSelected)) SelectedRows.Add(row);
            Pager.Total = _all.Count;
            Slice();
            State = _all.Count == 0 ? ListState.Empty : ListState.Loaded;
            StatusMessage = $"共 {_all.Count} 条物料" + (string.IsNullOrEmpty(Keyword) ? "" : $"（关键字「{Keyword.Trim()}」）");
            RefreshSummary();
        }
        catch (Exception ex)
        {
            State = ListState.Failed;
            StatusMessage = "加载失败：" + Format.Error(ex);
        }
        await LoadHandlersAsync();
    }

    private async Task LoadHandlersAsync()
    {
        try
        {
            Handlers = new ObservableCollection<PersonOptionVO>(
                await Api.GetListAsync<PersonOptionVO>("/api/stock/person-options"));
        }
        catch (Exception ex)
        {
            StatusMessage = "经手人列表加载失败：" + Format.Error(ex);
        }
    }

    private Task OnPagerChangedAsync()
    {
        Slice();
        return Task.CompletedTask;
    }

    private void Slice()
    {
        var from = (Pager.Page - 1) * Pager.PageSize;
        Rows = new ObservableCollection<StockIoRow>(_all.Skip(from).Take(Pager.PageSize));
    }

    private void OnRowSelectionChanged(StockIoRow row)
    {
        if (row.IsSelected)
        {
            if (!SelectedRows.Contains(row)) SelectedRows.Add(row);
        }
        else
        {
            SelectedRows.Remove(row);
        }
        RefreshSummary();
    }

    private void OnRowQuantityChanged(StockIoRow row) => RefreshSummary();

    /// <summary>重算合计与出库库存预警。</summary>
    private void RefreshSummary()
    {
        decimal total = 0;
        var warn = new List<string>();
        foreach (var row in SelectedRows)
        {
            if (row.ParsedQuantity() is not { } qty || qty <= 0) continue;
            total += qty;
            if (!Inbound && row.Stock < qty) warn.Add(row.MaterialCode);
        }
        SelectedCount = SelectedRows.Count;
        SummaryText = Format.Decimal(total);
        WarningText = warn.Count == 0 ? "" : $"库存不足：{string.Join("、", warn)}";
    }

    /// <summary>右侧明细里移除一项（等同取消勾选）。</summary>
    [RelayCommand]
    private void RemoveRow(StockIoRow? row)
    {
        if (row is not null) row.IsSelected = false;
    }

    [RelayCommand]
    private async Task SubmitAsync()
    {
        var items = new List<OrderItemRequest>();
        var errors = new List<string>();
        foreach (var row in SelectedRows)
        {
            if (row.ParsedQuantity() is not { } qty)
            {
                errors.Add($"物料「{row.Label}」未填写数量");
                continue;
            }
            if (qty <= 0)
            {
                errors.Add($"物料「{row.MaterialCode}」数量须大于 0");
                continue;
            }
            if (!Inbound && row.Stock < qty)
            {
                errors.Add($"物料「{row.Label}」库存不足（当前 {row.StockStr}，申请 {Format.Decimal(qty)}）");
                continue;
            }
            items.Add(new OrderItemRequest { MaterialId = row.Id, Quantity = qty });
        }

        if (errors.Count > 0) { await Dialogs.ErrorAsync(string.Join("\n", errors)); return; }
        if (items.Count == 0) { await Dialogs.InfoAsync("请至少勾选一条物料并填写数量"); return; }
        if (SelectedHandler is not { } handler) { await Dialogs.InfoAsync("请选择经手人"); return; }
        if (OrderDate is not { } date) { await Dialogs.InfoAsync("请选择单据日期"); return; }

        if (!await Dialogs.ConfirmAsync(
                $"提交{ModeLabel}单：{items.Count} 条明细，合计 {Format.Decimal(items.Sum(i => i.Quantity))}，经手人 {handler.Label}？",
                $"{ModeLabel}确认"))
            return;

        var request = new OrderCreateRequest
        {
            OrderType = Inbound ? "IN" : "OUT",
            OrderDate = date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            HandlerId = handler.Id,
            Remark = string.IsNullOrWhiteSpace(Remark) ? null : Remark.Trim(),
            Items = items,
        };
        try
        {
            var orderNo = await Api.PostAsync<string>("/api/stock/orders", request);
            foreach (var row in _all)
            {
                row.IsSelected = false;
                row.QuantityText = "";
            }
            Remark = "";
            await Dialogs.SuccessAsync($"{ModeLabel}单 {orderNo} 创建成功，共 {items.Count} 条明细。\n可到「单据查询」查看详情。", "提交成功");
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            // SP 驳回（409：库存不足 / 物料不存在 / 重复等）文案原样透传
            await Dialogs.ErrorAsync($"{ModeLabel}失败：\n{Format.Error(ex)}");
        }
    }
}

/// <summary>进仓录入（程序名 rg2402_11_12_13_stock-in）。</summary>
public sealed class StockInViewModel(ApiClient api, DialogService dialogs) : StockIoViewModel(true, api, dialogs);

/// <summary>出仓录入（程序名 rg2402_11_12_13_stock-out）。</summary>
public sealed class StockOutViewModel(ApiClient api, DialogService dialogs) : StockIoViewModel(false, api, dialogs);
