using System.Collections.ObjectModel;
using System.Globalization;
using System.Net;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>
/// 仓库账本（FR-5-3）：给定年份和物料，打印各日期的进 / 出 / 结存。先分页预览再导出。
/// GET /api/reports/ledger/{materialCode}/{yyyy}/preview、GET /api/reports/ledger/{materialCode}/{yyyy}?format=
/// </summary>
public sealed partial class ReportLedgerViewModel : ViewModelBase, IPageActivatable
{
    private const string Hint = "选择物料和年份后自动预览";

    private readonly ApiClient _api;
    private readonly DialogService _dialogs;

    public ReportLedgerViewModel(ApiClient api, DialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        Pager.Changed += () => LoadPreviewAsync();
    }

    public override string Title => "仓库账本";

    public int[] Years { get; } = ReportHelpers.Years();
    public string[] Formats => ReportHelpers.FormatLabels;

    public Pager Pager { get; } = new();

    [ObservableProperty] private ObservableCollection<MaterialOption> _materials = [];

    [ObservableProperty] private MaterialOption? _selectedMaterial;

    [ObservableProperty] private int _year = DateTime.Now.Year;

    [ObservableProperty] private string _formatLabel = ReportHelpers.FormatLabels[0];

    [ObservableProperty] private ObservableCollection<LedgerPreviewRow> _rows = [];

    [ObservableProperty] private ListState _state = ListState.Loaded;

    [ObservableProperty] private string _statusMessage = Hint;

    /// <summary>账头：物料 + 期初余额。</summary>
    [ObservableProperty] private string _headerText = "";

    [ObservableProperty] private bool _isExporting;

    public string ExportLabel => IsExporting ? "导出中…" : "导出";

    partial void OnIsExportingChanged(bool value) => OnPropertyChanged(nameof(ExportLabel));

    public string Placeholder => State switch
    {
        ListState.Loading => "加载中…",
        ListState.Failed => StatusMessage,
        _ => $"{Year} 年无进出仓流水",
    };

    partial void OnStateChanged(ListState value) => OnPropertyChanged(nameof(Placeholder));

    public async Task ActivateAsync()
    {
        try
        {
            Materials = new ObservableCollection<MaterialOption>(await _api.GetListAsync<MaterialOption>("/api/stats/material-options"));
            SelectedMaterial = Materials.FirstOrDefault();
        }
        catch (Exception ex)
        {
            StatusMessage = "加载物料选项失败：" + Format.Error(ex);
        }
    }

    partial void OnSelectedMaterialChanged(MaterialOption? value) => _ = ReloadAsync();

    partial void OnYearChanged(int value) => _ = ReloadAsync();

    private async Task ReloadAsync()
    {
        Rows = [];
        HeaderText = "";
        Pager.Page = 1;
        Pager.Total = 0;
        if (SelectedMaterial is null) { State = ListState.Loaded; StatusMessage = Hint; return; }
        await LoadPreviewAsync();
    }

    private async Task LoadPreviewAsync()
    {
        if (SelectedMaterial is not { } material) return;
        State = ListState.Loading;
        try
        {
            var code = Uri.EscapeDataString(material.MaterialCode ?? "");
            var preview = await _api.GetAsync<LedgerPreview>(
                $"/api/reports/ledger/{code}/{Year}/preview",
                new Dictionary<string, string?> { ["page"] = Pager.Page.ToString(), ["size"] = Pager.PageSize.ToString() });

            Pager.Total = preview.Total;
            if (preview.Page != Pager.Page)
            {
                Pager.Page = (int)preview.Page;
                await LoadPreviewAsync();
                return;
            }
            Rows = new ObservableCollection<LedgerPreviewRow>(preview.Records);
            HeaderText = $"{preview.MaterialCode} {preview.MaterialName} {preview.Spec}（{preview.Unit}） · 期初余额 {preview.OpeningBalance}";
            State = Rows.Count == 0 ? ListState.Empty : ListState.Loaded;
            StatusMessage = $"{Year} 年共 {preview.Total} 条日流水";
        }
        catch (Exception ex)
        {
            State = ListState.Failed;
            StatusMessage = "预览加载失败：" + Format.Error(ex);
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (SelectedMaterial is not { } material) { await _dialogs.WarnAsync("请先选择物料"); return; }
        var fmt = ReportHelpers.FormatKey(FormatLabel);
        var ext = ReportHelpers.Extension(fmt);
        var code = Uri.EscapeDataString(material.MaterialCode ?? "");
        IsExporting = true;
        try
        {
            var bytes = await _api.DownloadAsync($"/api/reports/ledger/{code}/{Year}",
                new Dictionary<string, string?> { ["format"] = fmt });
            StatusMessage = await _dialogs.SaveBytesAsync($"仓库账本_{material.MaterialCode}_{Year}{ext}", ext, bytes);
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
