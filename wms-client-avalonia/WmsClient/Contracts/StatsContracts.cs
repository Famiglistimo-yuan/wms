namespace WmsClient.Contracts;

public sealed class MaterialFlowStat
{
    public string? MaterialCode { get; set; }
    public string? Name { get; set; }
    public string? Spec { get; set; }
    public string? Unit { get; set; }
    public decimal InQty { get; set; }
    public decimal OutQty { get; set; }
    public decimal TotalFlow { get; set; }
}

/// <summary>GET /api/stats/material-flow?from&amp;to：items 按流动量降序；minFlowMaterials 为流动量最小的物料（可并列）。</summary>
public sealed class MaterialFlowReport
{
    public List<MaterialFlowStat> Items { get; set; } = [];
    public List<MaterialFlowStat> MinFlowMaterials { get; set; } = [];
}

/// <summary>GET /api/stats/material-options。</summary>
public sealed class MaterialOption
{
    public string? MaterialCode { get; set; }
    public string? Name { get; set; }

    public string Label => $"{MaterialCode} {Name}".Trim();
}

/// <summary>月度进出仓单预览行（按单号顺序，一条明细一行）。</summary>
public sealed class MonthlyOrderPreviewRow
{
    public string? OrderNo { get; set; }
    public string? TypeLabel { get; set; }
    public string? OrderDate { get; set; }
    public string? OperatorName { get; set; }
    public string? HandlerName { get; set; }
    public string? MaterialCode { get; set; }
    public string? MaterialName { get; set; }
    public string? Unit { get; set; }
    public string? Quantity { get; set; }
    public string? Remark { get; set; }
}

/// <summary>仓库账本预览：GET /api/reports/ledger/{materialCode}/{yyyy}/preview?page&amp;size（服务端分页的日流水）。</summary>
public sealed class LedgerPreview
{
    public string? MaterialCode { get; set; }
    public string? MaterialName { get; set; }
    public string? Spec { get; set; }
    public string? Unit { get; set; }
    public string? OpeningBalance { get; set; }
    public List<LedgerPreviewRow> Records { get; set; } = [];
    public long Total { get; set; }
    public long Page { get; set; }
    public long Size { get; set; }
}

public sealed class LedgerPreviewRow
{
    public string? OrderDate { get; set; }
    public string? InQty { get; set; }
    public string? OutQty { get; set; }
    public string? Balance { get; set; }
}
