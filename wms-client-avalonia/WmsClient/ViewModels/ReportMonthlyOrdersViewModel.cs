using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>两个报表面板共用：年份候选（当前年−5…+1）、格式选项与换算。</summary>
public static class ReportHelpers
{
    public static readonly string[] FormatLabels = ["Excel (.xlsx)", "Word (.docx)"];

    public static int[] Years()
    {
        var y = DateTime.Now.Year;
        return Enumerable.Range(y - 5, 7).ToArray();
    }

    /// <summary>"Excel (.xlsx)" → "excel"；"Word (.docx)" → "word"。</summary>
    public static string FormatKey(string? label) => label?.StartsWith("Word", StringComparison.Ordinal) == true ? "word" : "excel";

    public static string Extension(string formatKey) => formatKey == "word" ? ".docx" : ".xlsx";
}

/// <summary>
/// 月度进出仓单（FR-5-2）：按单号顺序打印给定月份的全部单据。先分页预览再导出 Excel / Word。
/// GET /api/reports/monthly-orders/{yyyyMM}/preview、GET /api/reports/monthly-orders/{yyyyMM}?format=
/// </summary>
public sealed partial class ReportMonthlyOrdersViewModel : ViewModelBase
{
    private const string Hint = "选择年月后点击「预览」查看将导出的数据";

    private readonly ApiClient _api;
    private readonly DialogService _dialogs;

    public ReportMonthlyOrdersViewModel(ApiClient api, DialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        Pager.Changed += () => LoadPreviewAsync();
    }

    public override string Title => "月度进出仓单";

    public int[] Years { get; } = ReportHelpers.Years();
    public int[] Months { get; } = Enumerable.Range(1, 12).ToArray();
    public string[] Formats => ReportHelpers.FormatLabels;

    public Pager Pager { get; } = new();

    [ObservableProperty] private int _year = DateTime.Now.Year;

    [ObservableProperty] private int _month = DateTime.Now.Month;

    [ObservableProperty] private string _formatLabel = ReportHelpers.FormatLabels[0];

    [ObservableProperty] private ObservableCollection<MonthlyOrderPreviewRow> _rows = [];

    [ObservableProperty] private ListState _state = ListState.Empty;

    [ObservableProperty] private string _statusMessage = Hint;

    [ObservableProperty] private bool _isExporting;

    public string ExportLabel => IsExporting ? "导出中…" : "导出";

    partial void OnIsExportingChanged(bool value) => OnPropertyChanged(nameof(ExportLabel));

    private string Ym => $"{Year}{Month:00}";

    public string Placeholder => State switch
    {
        ListState.Loading => "加载中…",
        ListState.Failed => StatusMessage,
        _ => $"{Year} 年 {Month} 月无进出仓单据",
    };

    partial void OnStateChanged(ListState value) => OnPropertyChanged(nameof(Placeholder));

    /// <summary>年月变化即清空预览，避免把上个月的预览当成导出依据。</summary>
    partial void OnYearChanged(int value) => ResetPreview();

    partial void OnMonthChanged(int value) => ResetPreview();

    private void ResetPreview()
    {
        Pager.Page = 1;
        Pager.Total = 0;
        Rows = [];
        State = ListState.Empty;
        StatusMessage = Hint;
    }

    [RelayCommand]
    private async Task PreviewAsync()
    {
        Pager.Page = 1;
        await LoadPreviewAsync();
    }

    private async Task LoadPreviewAsync()
    {
        State = ListState.Loading;
        try
        {
            var page = await _api.GetPageAsync<MonthlyOrderPreviewRow>(
                $"/api/reports/monthly-orders/{Ym}/preview",
                new Dictionary<string, string?> { ["page"] = Pager.Page.ToString(), ["size"] = Pager.PageSize.ToString() });
            Pager.Total = page.Total;
            if (page.Page != Pager.Page)
            {
                Pager.Page = (int)page.Page;
                await LoadPreviewAsync();
                return;
            }
            Rows = new ObservableCollection<MonthlyOrderPreviewRow>(page.Records);
            State = Rows.Count == 0 ? ListState.Empty : ListState.Loaded;
            StatusMessage = $"{Year} 年 {Month} 月共 {page.Total} 条明细";
        }
        catch (Exception ex)
        {
            State = ListState.Failed;
            StatusMessage = "预览加载失败：" + Format.Error(ex);
        }
    }

    /// <summary>导出当前月份全部单据（不受预览分页影响）。</summary>
    [RelayCommand]
    private async Task ExportAsync()
    {
        var fmt = ReportHelpers.FormatKey(FormatLabel);
        var ext = ReportHelpers.Extension(fmt);
        IsExporting = true;
        try
        {
            var bytes = await _api.DownloadAsync($"/api/reports/monthly-orders/{Ym}",
                new Dictionary<string, string?> { ["format"] = fmt });
            StatusMessage = await _dialogs.SaveBytesAsync($"月度进出仓单_{Ym}{ext}", ext, bytes);
        }
        catch (Exception ex)
        {
            await _dialogs.ErrorAsync("导出失败：" + Format.Error(ex));
        }
        finally
        {
            IsExporting = false;
        }
    }
}
