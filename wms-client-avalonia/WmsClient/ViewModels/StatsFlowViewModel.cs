using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Controls;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>
/// 物料流量统计（FR-5-1）：指定区间各物料进出仓数量柱状图 + 流动量最小的物料。
/// 大数据量统计耗时长，进面板不自动查询，等用户点「统计」；图表只画流动量最高的前 MaxChartItems 项。
/// </summary>
public sealed partial class StatsFlowViewModel : ViewModelBase
{
    public const int MaxChartItems = 30;

    private readonly ApiClient _api;
    private readonly DialogService _dialogs;

    public StatsFlowViewModel(ApiClient api, DialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        var today = DateTimeOffset.Now.Date;
        _from = new DateTimeOffset(new DateTime(today.Year, today.Month, 1));
        _to = today;
    }

    public override string Title => "物料流量统计";

    [ObservableProperty] private DateTimeOffset? _from;

    [ObservableProperty] private DateTimeOffset? _to;

    [ObservableProperty] private IReadOnlyList<BarChartItem> _chartItems = Array.Empty<BarChartItem>();

    [ObservableProperty] private ObservableCollection<FlowRow> _items = [];

    // KPI 卡
    [ObservableProperty] private string _totalIn = "0";

    [ObservableProperty] private string _totalOut = "0";

    [ObservableProperty] private string _rangeText = "";

    /// <summary>流动量最小的物料（可并列），右侧卡片逐条列出。</summary>
    [ObservableProperty] private ObservableCollection<MinFlowRow> _minFlowItems = [];

    [ObservableProperty] private int _minFlowCount;

    [ObservableProperty] private string _minFlowCaption = "尚未统计";

    [ObservableProperty] private string _statusMessage = "";

    [ObservableProperty] private bool _isLoading;

    /// <summary>图表遮罩状态：统计中 / 尚未查询 / 已有数据。</summary>
    public ListState OverlayState => IsLoading ? ListState.Loading : ChartItems.Count == 0 ? ListState.Empty : ListState.Loaded;

    public string Placeholder => IsLoading ? "统计中，数据量大时可能需要几秒…" : "选择区间后点击「统计」";

    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(OverlayState));

    partial void OnChartItemsChanged(IReadOnlyList<BarChartItem> value) => OnPropertyChanged(nameof(OverlayState));

    [RelayCommand]
    private async Task QueryAsync()
    {
        if (From is not { } from || To is not { } to) { await _dialogs.WarnAsync("请选择起始与截止日期"); return; }
        if (from.Date > to.Date) { await _dialogs.WarnAsync("起始日期不能晚于截止日期"); return; }

        IsLoading = true;
        try
        {
            var report = await _api.GetAsync<MaterialFlowReport>("/api/stats/material-flow", new Dictionary<string, string?>
            {
                ["from"] = from.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["to"] = to.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            });

            Items = new ObservableCollection<FlowRow>(report.Items.Select(i => new FlowRow(i)));
            ChartItems = report.Items.Take(MaxChartItems)
                .Select(i => new BarChartItem($"{i.MaterialCode} {i.Name}", i.InQty, i.OutQty))
                .ToList();

            TotalIn = Format.Decimal(report.Items.Sum(i => i.InQty));
            TotalOut = Format.Decimal(report.Items.Sum(i => i.OutQty));
            RangeText = $"{from.Date:M 月 d 日} — {to.Date:M 月 d 日}";

            MinFlowItems = new ObservableCollection<MinFlowRow>(report.MinFlowMaterials.Select(i => new MinFlowRow(i)));
            MinFlowCount = MinFlowItems.Count;
            MinFlowCaption = MinFlowCount == 0
                ? "暂无物料数据"
                : MinFlowCount == 1 ? "流动量最小的物料" : $"流动量最小的物料（{MinFlowCount} 种并列）";

            StatusMessage = $"共 {report.Items.Count} 种物料"
                            + (report.Items.Count > MaxChartItems ? $"，图中仅显示流动量前 {MaxChartItems} 项，完整数据见下表" : "");
        }
        catch (Exception ex)
        {
            await _dialogs.ErrorAsync("统计失败：" + Format.Error(ex));
        }
        finally
        {
            IsLoading = false;
        }
    }
}

/// <summary>流量统计表格行：数量去尾零展示。</summary>
public sealed class FlowRow(MaterialFlowStat s)
{
    public string MaterialCode => s.MaterialCode ?? "";
    public string Name => s.Name ?? "";
    public string Spec => s.Spec ?? "";
    public string Unit => s.Unit ?? "";
    public string In => Format.Decimal(s.InQty);
    public string Out => Format.Decimal(s.OutQty);
    public string Total => Format.Decimal(s.TotalFlow);
}

/// <summary>「流动量最小」卡片的一行。</summary>
public sealed class MinFlowRow(MaterialFlowStat s)
{
    public string MaterialCode => s.MaterialCode ?? "";
    public string Name => s.Name ?? "";
    public string Unit => s.Unit ?? "";
    public string In => Format.Decimal(s.InQty);
    public string Out => Format.Decimal(s.OutQty);
    public string Total => Format.Decimal(s.TotalFlow);
}
