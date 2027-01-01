namespace WmsClient.Contracts;

/// <summary>登录请求；口令走 EncryptedPassword（RSA-OAEP），Password 仅开发联调。</summary>
public sealed class LoginRequest
{
    public string Username { get; set; } = "";
    public string? Password { get; set; }
    public string? EncryptedPassword { get; set; }
}

public sealed class LoginResponse
{
    public string? Token { get; set; }
    public string? Username { get; set; }
    public string? PersonCode { get; set; }
    public string? RealName { get; set; }
    public List<string> Permissions { get; set; } = [];
}

/// <summary>GET /api/auth/public-key 的 data。keySize 服务端给的是字符串。</summary>
public sealed class PublicKeyResponse
{
    public string? PublicKey { get; set; }
    public string? Algorithm { get; set; }
    public string? KeySize { get; set; }
}

/// <summary>GET /api/version 的 data（FR-6）。</summary>
public sealed class VersionInfo
{
    public string? Version { get; set; }
    public string? DownloadUrl { get; set; }
    public string? Md5 { get; set; }
}
