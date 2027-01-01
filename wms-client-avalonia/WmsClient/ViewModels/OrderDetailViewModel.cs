using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>单据详情弹窗的 VM：主表信息 + 明细行。</summary>
public sealed class OrderDetailViewModel : ViewModelBase
{
    public OrderDetailViewModel(OrderDetailVO detail)
    {
        var o = detail.Order ?? new OrderVO();
        OrderNo = o.OrderNo ?? "";
        TypeLabel = o.OrderType == "IN" ? "进仓" : "出仓";
        OrderDate = o.OrderDate ?? "";
        OperatorName = o.OperatorName ?? "";
        HandlerName = o.HandlerName ?? "";
        Remark = string.IsNullOrEmpty(o.Remark) ? "（无）" : o.Remark;
        Items = new ObservableCollection<OrderItemRow>(detail.Items.Select(i => new OrderItemRow(i)));
    }

    public override string Title => "单据详情 — " + OrderNo;

    public string OrderNo { get; }
    public string TypeLabel { get; }
    public string OrderDate { get; }
    public string OperatorName { get; }
    public string HandlerName { get; }
    public string Remark { get; }
    public ObservableCollection<OrderItemRow> Items { get; }
}

public sealed class OrderItemRow(OrderItemVO vo)
{
    public string MaterialCode => vo.MaterialCode ?? "";
    public string MaterialName => vo.MaterialName ?? "";
    public string Spec => vo.Spec ?? "";
    public string Unit => vo.Unit ?? "";
    public string Quantity => Format.Decimal(vo.Quantity);
}
