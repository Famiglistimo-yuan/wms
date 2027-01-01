namespace WmsClient.Services;

/// <summary>业务错误（code != 0）或 HTTP 非 200；Code 为业务码，无业务码时为 0。网络异常不走此类。</summary>
public sealed class ApiException : Exception
{
    public int Code { get; }

    public ApiException(string message) : base(message) => Code = 0;

    public ApiException(int code, string message) : base(message) => Code = code;
}
