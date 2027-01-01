using System.Text.Json;

namespace WmsClient.Contracts;

/// <summary>服务端 Jackson 默认 camelCase；C# 属性 PascalCase，读取大小写不敏感。</summary>
public static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
