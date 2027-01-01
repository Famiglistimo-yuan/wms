namespace WmsClient.Contracts;

/// <summary>物料档案（服务端 MaterialVO）。</summary>
public sealed class MaterialVO
{
    public long Id { get; set; }
    public string? MaterialCode { get; set; }
    public string? Name { get; set; }
    public string? Spec { get; set; }
    public string? Unit { get; set; }
    public decimal Stock { get; set; }
    public string? Remark { get; set; }
}

/// <summary>POST /api/materials。stock 默认 0（FR-1-3-4）。</summary>
public sealed class MaterialCreateRequest
{
    public string MaterialCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Spec { get; set; }
    public string Unit { get; set; } = "";
    public decimal Stock { get; set; }
    public string? Remark { get; set; }
}

/// <summary>PUT /api/materials/{id}。不含库存：库存变更只能经进出仓存储过程。</summary>
public sealed class MaterialUpdateRequest
{
    public string? Name { get; set; }
    public string? Spec { get; set; }
    public string? Unit { get; set; }
    public string? Remark { get; set; }
}
