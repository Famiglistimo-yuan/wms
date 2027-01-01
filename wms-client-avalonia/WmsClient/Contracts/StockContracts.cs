namespace WmsClient.Contracts;

/// <summary>POST /api/stock/orders。明细长度 1 即单物料（FR-2），N 即多物料（FR-3）；操作人由服务端取当前登录用户。</summary>
public sealed class OrderCreateRequest
{
    /// <summary>IN = 进仓，OUT = 出仓。</summary>
    public string OrderType { get; set; } = "";

    /// <summary>yyyy-MM-dd，SP 按日期分片生成单号流水。</summary>
    public string OrderDate { get; set; } = "";

    /// <summary>经手人（人员档案 id）。</summary>
    public long HandlerId { get; set; }

    public string? Remark { get; set; }

    public List<OrderItemRequest> Items { get; set; } = [];
}

public sealed class OrderItemRequest
{
    public long MaterialId { get; set; }
    public decimal Quantity { get; set; }
}

/// <summary>进出仓单主表行（GET /api/stock/orders 的 records）。</summary>
public sealed class OrderVO
{
    public long Id { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderType { get; set; }
    public string? OrderDate { get; set; }
    public string? OperatorName { get; set; }
    public string? HandlerName { get; set; }
    public long ItemCount { get; set; }
    public decimal TotalQuantity { get; set; }
    public string? Remark { get; set; }
}

public sealed class OrderItemVO
{
    public string? MaterialCode { get; set; }
    public string? MaterialName { get; set; }
    public string? Spec { get; set; }
    public string? Unit { get; set; }
    public decimal Quantity { get; set; }
}

/// <summary>GET /api/stock/orders/{id}。</summary>
public sealed class OrderDetailVO
{
    public OrderVO? Order { get; set; }
    public List<OrderItemVO> Items { get; set; } = [];
}

/// <summary>人员下拉选项（经手人 / 用户关联人员）。</summary>
public sealed class PersonOptionVO
{
    public long Id { get; set; }
    public string? PersonCode { get; set; }
    public string? RealName { get; set; }

    public string Label => $"{PersonCode} {RealName}".Trim();
}
