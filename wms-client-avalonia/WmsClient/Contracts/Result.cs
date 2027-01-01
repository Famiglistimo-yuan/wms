namespace WmsClient.Contracts;

/// <summary>Result 信封的非泛型视图，供 ApiClient 统一校验 code。</summary>
public interface IResultEnvelope
{
    int Code { get; }
    string? Message { get; }
}

/// <summary>统一响应信封（技术方案 §6.1）：HTTP 恒 200，成败看 Code。</summary>
public sealed class Result<T> : IResultEnvelope
{
    public int Code { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
}

/// <summary>分页结果（§6.4）：records / total / page / size。</summary>
public sealed class PageResult<T>
{
    public List<T> Records { get; set; } = [];
    public long Total { get; set; }
    public long Page { get; set; }
    public long Size { get; set; }
}

/// <summary>业务错误码，与 wms-common ErrorCode 对齐。</summary>
public static class ErrorCode
{
    public const int Success = 0;
    public const int BadRequest = 400;
    public const int Unauthorized = 401;
    public const int Forbidden = 403;
    public const int Conflict = 409;
    public const int DecryptFailed = 422;
    public const int ServerError = 500;
}
