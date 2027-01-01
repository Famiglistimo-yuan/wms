namespace WmsClient.Contracts;

/// <summary>人员档案（服务端 PersonVO）。</summary>
public sealed class PersonVO
{
    public long Id { get; set; }
    public string? PersonCode { get; set; }
    public string? Name { get; set; }
    public string? Gender { get; set; }
    /// <summary>yyyy-MM-dd；服务端 LocalDate 序列化为字符串。</summary>
    public string? BirthDate { get; set; }
    public string? IdCard { get; set; }
    public string? Hometown { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Remark { get; set; }
}

/// <summary>POST /api/persons。createUser 为 true 时同事务创建关联登录账号（FR-4-1）。</summary>
public sealed class PersonCreateRequest
{
    public string PersonCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Gender { get; set; } = "";
    public string? BirthDate { get; set; }
    public string? IdCard { get; set; }
    public string? Hometown { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Remark { get; set; }
    public bool? CreateUser { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}

/// <summary>PUT /api/persons/{id}。全量提交 String 字段：空串 = 清空；birthDate 为 null = 不改。</summary>
public sealed class PersonUpdateRequest
{
    public string? Name { get; set; }
    public string? Gender { get; set; }
    public string? BirthDate { get; set; }
    public string? IdCard { get; set; }
    public string? Hometown { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Remark { get; set; }
}
