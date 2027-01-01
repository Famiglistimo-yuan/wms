using System.Text.Json;
using WmsClient.Contracts;

namespace WmsClient.Tests;

public class ResultJsonTests
{
    private static readonly JsonSerializerOptions Json = ApiJson.Options;

    [Fact]
    public void Deserialize_SuccessEnvelope_WithPermissions()
    {
        const string json = """{"code":0,"message":"ok","data":{"token":"t.k","username":"admin","personCode":"P001","realName":"管理员","permissions":["menu.person.view","menu.stock.in"]}}""";

        var result = JsonSerializer.Deserialize<Result<LoginResponse>>(json, Json)!;

        Assert.Equal(ErrorCode.Success, result.Code);
        Assert.Equal("t.k", result.Data!.Token);
        Assert.Equal("管理员", result.Data.RealName);
        Assert.Equal(new[] { "menu.person.view", "menu.stock.in" }, result.Data.Permissions);
    }

    [Fact]
    public void Deserialize_ErrorEnvelope_WithNullData()
    {
        const string json = """{"code":401,"message":"未登录或登录已过期","data":null}""";

        var result = JsonSerializer.Deserialize<Result<JsonElement>>(json, Json)!;

        Assert.Equal(ErrorCode.Unauthorized, result.Code);
        Assert.Equal("未登录或登录已过期", result.Message);
    }

    [Fact]
    public void Deserialize_PageResult()
    {
        const string json = """{"code":0,"message":"ok","data":{"records":[{"id":"7","orderNo":"IN20260101001"}],"total":41,"page":2,"size":20}}""";

        var page = JsonSerializer.Deserialize<Result<PageResult<JsonElement>>>(json, Json)!.Data!;

        Assert.Equal(41, page.Total);
        Assert.Equal(2, page.Page);
        Assert.Single(page.Records);
        Assert.Equal("IN20260101001", page.Records[0].GetProperty("orderNo").GetString());
    }

    /// <summary>JavaFX 版用 Map 序列化，null 字段显式输出（如 birthDate:null 表示不修改）；此处保持一致。</summary>
    [Fact]
    public void Serialize_LoginRequest_UsesCamelCase_AndKeepsExplicitNulls()
    {
        var json = JsonSerializer.Serialize(
            new LoginRequest { Username = "admin", EncryptedPassword = "cipher" }, Json);

        Assert.Contains("\"username\":\"admin\"", json);
        Assert.Contains("\"encryptedPassword\":\"cipher\"", json);
        Assert.Contains("\"password\":null", json);
    }

    [Fact]
    public void Deserialize_PublicKeyResponse_KeySizeIsString()
    {
        const string json = """{"code":0,"message":"ok","data":{"publicKey":"MIIBIjANBg","algorithm":"RSA","keySize":"2048"}}""";

        var key = JsonSerializer.Deserialize<Result<PublicKeyResponse>>(json, Json)!.Data!;

        Assert.Equal("MIIBIjANBg", key.PublicKey);
        Assert.Equal("2048", key.KeySize);
    }
}
