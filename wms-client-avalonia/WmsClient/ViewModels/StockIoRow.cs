using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>进出仓录入的物料行：物料字段 + 勾选 / 数量输入（FR-2/3 一单多料）。</summary>
public sealed partial class StockIoRow(MaterialVO vo) : ObservableObject
{
    public MaterialVO Vo { get; } = vo;

    public long Id => Vo.Id;
    public string MaterialCode => Vo.MaterialCode ?? "";
    public string Name => Vo.Name ?? "";
    public string Spec => Vo.Spec ?? "";
    public string Unit => Vo.Unit ?? "";
    public decimal Stock => Vo.Stock;
    public string StockStr => Format.Decimal(Vo.Stock);

    /// <summary>明细列表里显示用的「代码 名称」。</summary>
    public string Label => $"{MaterialCode} {Name}";

    [ObservableProperty] private bool _isSelected;

    [ObservableProperty] private string _quantityText = "";

    /// <summary>勾选变化：页面据此维护「当前单据」的明细列表。</summary>
    public event Action<StockIoRow>? SelectionChanged;

    /// <summary>数量变化：页面据此重算合计与库存预警。</summary>
    public event Action<StockIoRow>? QuantityChanged;

    partial void OnIsSelectedChanged(bool value) => SelectionChanged?.Invoke(this);

    partial void OnQuantityTextChanged(string value) => QuantityChanged?.Invoke(this);

    /// <summary>解析数量输入；空白或非法返回 null。</summary>
    public decimal? ParsedQuantity() =>
        decimal.TryParse(QuantityText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;
}
