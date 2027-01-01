namespace WmsClient.Contracts;

/// <summary>系统管理员账号（口令可改，状态与权限不可改、不可删）。</summary>
public static class WmsConstants
{
    public const string SystemAdminUsername = "admin";
}

public sealed class UserVO
{
    public long Id { get; set; }
    public string? Username { get; set; }
    public long? PersonId { get; set; }
    public string? PersonCode { get; set; }
    public string? RealName { get; set; }
    /// <summary>1 = 启用，0 = 停用。</summary>
    public int Status { get; set; }

    public bool IsAdmin => Username == WmsConstants.SystemAdminUsername;

    public string DisplayName => $"{Username}（{RealName}）";
}

/// <summary>POST /api/users。</summary>
public sealed class UserCreateRequest
{
    public string Username { get; set; } = "";
    public long PersonId { get; set; }
    public string Password { get; set; } = "";
}

/// <summary>PUT /api/users/{id}：不填的字段表示不改。</summary>
public sealed class UserUpdateRequest
{
    public string? Password { get; set; }
    public int? Status { get; set; }
}

/// <summary>POST /api/users/{id}/permissions：全量覆盖直接授权，同一 permId 不得同时出现在两边。</summary>
public sealed class UserPermissionGrantRequest
{
    public List<long> Allow { get; set; } = [];
    public List<long> Deny { get; set; } = [];
}

/// <summary>GET /api/users/{id}/permissions。</summary>
public sealed class UserPermissionVO
{
    public List<long>? AllowPermIds { get; set; }
    public List<long>? DenyPermIds { get; set; }
}

/// <summary>GET /api/roles/permissions：全部菜单项资源。</summary>
public sealed class PermissionVO
{
    public long Id { get; set; }
    public string? PermCode { get; set; }
    public string? PermName { get; set; }
    public int? SortOrder { get; set; }
}
