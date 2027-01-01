using System.Security.Cryptography;
using System.Text;
using WmsClient.Services;

namespace WmsClient.Tests;

/// <summary>用测试生成的密钥对验证客户端加密参数与服务端 RsaUtil 的解密参数一致。</summary>
public class RsaServiceTests
{
    private static (string PublicBase64, RSA Rsa) NewKey()
    {
        var rsa = RSA.Create(2048);
        return (Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()), rsa);
    }

    [Fact]
    public void Encrypt_ThenDecryptWithOaepSha256_RoundTrips()
    {
        var (pub, rsa) = NewKey();
        const string plain = "口令P@ss123";

        var cipher = Convert.FromBase64String(RsaService.Encrypt(pub, plain));

        Assert.Equal(plain, Encoding.UTF8.GetString(rsa.Decrypt(cipher, RSAEncryptionPadding.OaepSHA256)));
    }

    /// <summary>证明摘要确实是 SHA-256（而非 .NET 另一常见的 OAEP-SHA1），与服务端显式参数对齐。</summary>
    [Fact]
    public void Encrypt_UsesSha256_DecryptingWithSha1Fails()
    {
        var (pub, rsa) = NewKey();
        var cipher = Convert.FromBase64String(RsaService.Encrypt(pub, "abc123"));

        // ThrowsAny：macOS 上抛的是 CryptographicException 的子类（AppleCFErrorCryptographicException）
        Assert.ThrowsAny<CryptographicException>(() => rsa.Decrypt(cipher, RSAEncryptionPadding.OaepSHA1));
    }

    /// <summary>OAEP 填充带随机性，同一明文两次加密密文不同。</summary>
    [Fact]
    public void Encrypt_IsRandomized()
    {
        var (pub, _) = NewKey();

        Assert.NotEqual(RsaService.Encrypt(pub, "abc123"), RsaService.Encrypt(pub, "abc123"));
    }
}
