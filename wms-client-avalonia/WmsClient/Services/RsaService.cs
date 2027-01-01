using System.Security.Cryptography;
using System.Text;
using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>
/// 服务端 RSA 公钥缓存与口令加密（ADR-011）。公钥为 Base64 的 X.509 SPKI，
/// 填充 OAEP-SHA256 + MGF1-SHA256，与服务端 RsaUtil / RsaKeyHolder 的显式参数一致。
/// 服务端换钥后登录返回 422，调用方用 EncryptWithFreshKeyAsync 重拉公钥自动重试一次。
/// </summary>
public sealed class RsaService
{
    /// <summary>.NET 的 OaepSHA256 = SHA-256 摘要 + MGF1-SHA-256，对应 Java 的 OAEPParameterSpec(SHA-256, MGF1, SHA256)。</summary>
    private static readonly RSAEncryptionPadding Oaep = RSAEncryptionPadding.OaepSHA256;

    private readonly ApiClient _api;
    private string? _publicKey;

    public RsaService(ApiClient api) => _api = api;

    /// <summary>拉取并缓存公钥；失败抛出（启动预热时由调用方静默处理）。</summary>
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        var key = await _api.GetAsync<PublicKeyResponse>("/api/auth/public-key", ct: ct);
        if (string.IsNullOrWhiteSpace(key.PublicKey))
            throw new ApiException("服务端公钥响应缺 publicKey 字段");
        _publicKey = key.PublicKey;
    }

    /// <summary>用缓存公钥加密口令；未缓存则先拉取一次。</summary>
    public async Task<string> EncryptPasswordAsync(string plainPassword, CancellationToken ct = default)
    {
        var key = _publicKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            await RefreshAsync(ct);
            key = _publicKey;
        }
        return Encrypt(key!, plainPassword);
    }

    /// <summary>强制刷新公钥后加密（服务端换钥自愈路径）。</summary>
    public async Task<string> EncryptWithFreshKeyAsync(string plainPassword, CancellationToken ct = default)
    {
        await RefreshAsync(ct);
        return Encrypt(_publicKey!, plainPassword);
    }

    /// <summary>纯函数：Base64(X.509 SPKI) 公钥 + OAEP-SHA256 加密，返回 Base64 密文。</summary>
    public static string Encrypt(string base64PublicKey, string plaintext)
    {
        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(base64PublicKey), out _);
        return Convert.ToBase64String(rsa.Encrypt(Encoding.UTF8.GetBytes(plaintext), Oaep));
    }
}
