using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>
/// 服务端通信统一入口（对应 JavaFX 版 ApiClient）。错误契约见技术方案 §6.1：HTTP 恒 200，
/// 业务成败看 Result.code；code != 0 抛 ApiException，HTTP 非 200 也抛 ApiException，网络异常原样抛出。
/// 业务码 401 先触发 <see cref="Unauthorized"/> 再抛出，由壳层统一「清登录态 + 回登录页」。
/// </summary>
public sealed class ApiClient
{
    private readonly HttpClient _http;

    public string BaseUrl { get; }

    /// <summary>当前 Bearer token；设置后每次请求自动携带 Authorization 头。</summary>
    public string? BearerToken { get; set; }

    /// <summary>业务码 401 触发（在抛 ApiException 之前；可能在后台线程上回调）。</summary>
    public event Action? Unauthorized;

    public ApiClient(AppSettings settings)
    {
        BaseUrl = settings.ServerUrl;
        _http = new HttpClient(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(5) })
        {
            Timeout = TimeSpan.FromSeconds(10),
        };
    }

    /// <summary>GET，data 为单个对象。</summary>
    public async Task<T> GetAsync<T>(string path, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => (await SendAsync<Result<T>>(HttpMethod.Get, path, query, null, ct)).Data
           ?? throw new ApiException("服务端返回空数据");

    /// <summary>GET，data 为数组。</summary>
    public async Task<List<T>> GetListAsync<T>(string path, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => (await SendAsync<Result<List<T>>>(HttpMethod.Get, path, query, null, ct)).Data ?? [];

    /// <summary>GET，data 为分页对象。</summary>
    public async Task<PageResult<T>> GetPageAsync<T>(string path, IDictionary<string, string?>? query = null, CancellationToken ct = default)
        => (await SendAsync<Result<PageResult<T>>>(HttpMethod.Get, path, query, null, ct)).Data ?? new PageResult<T>();

    /// <summary>POST，只校验 code == 0。</summary>
    public Task PostAsync(string path, object body, CancellationToken ct = default)
        => SendVoidAsync(HttpMethod.Post, path, body, ct);

    /// <summary>POST，data 为单个对象。</summary>
    public async Task<T> PostAsync<T>(string path, object body, CancellationToken ct = default)
        => (await SendAsync<Result<T>>(HttpMethod.Post, path, null, body, ct)).Data
           ?? throw new ApiException("服务端返回空数据");

    /// <summary>PUT，只校验 code == 0。</summary>
    public Task PutAsync(string path, object body, CancellationToken ct = default)
        => SendVoidAsync(HttpMethod.Put, path, body, ct);

    /// <summary>DELETE，只校验 code == 0。</summary>
    public Task DeleteAsync(string path, CancellationToken ct = default)
        => SendVoidAsync(HttpMethod.Delete, path, null, ct);

    /// <summary>
    /// GET 下载二进制文件流（FR-5 报表导出）。响应 Content-Type 为 JSON 时说明走了统一失败契约，
    /// 解析后按业务码抛 ApiException。30 秒超时，比普通请求宽。
    /// </summary>
    public async Task<byte[]> DownloadAsync(string path, IDictionary<string, string?>? query = null, CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(30));
        using var response = await _http.GetAsync(BuildUri(path, query), HttpCompletionOption.ResponseHeadersRead, cts.Token);
        if (!response.IsSuccessStatusCode)
            throw new ApiException($"服务端返回 HTTP {(int)response.StatusCode}");

        var bytes = await response.Content.ReadAsByteArrayAsync(cts.Token);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
        if (!contentType.Contains("json", StringComparison.OrdinalIgnoreCase))
            return bytes;

        var result = JsonSerializer.Deserialize<Result<JsonElement>>(bytes, ApiJson.Options)
                     ?? throw new ApiException("导出失败：服务端返回了无法解析的响应");
        ThrowIfFailed(result.Code, result.Message);
        throw new ApiException("导出失败：服务端返回了 JSON 而非文件");
    }

    /// <summary>连通测试（「更多」面板排障用）：GET /api/version 公开接口，2 秒超时，HTTP 200 即通。</summary>
    public async Task<bool> PingAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            using var response = await _http.GetAsync(BuildUri("/api/version", null),
                HttpCompletionOption.ResponseHeadersRead, cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private Task SendVoidAsync(HttpMethod method, string path, object? body, CancellationToken ct)
        => SendAsync<Result<JsonElement>>(method, path, null, body, ct);

    private async Task<T> SendAsync<T>(HttpMethod method, string path,
        IDictionary<string, string?>? query, object? body, CancellationToken ct) where T : IResultEnvelope
    {
        using var request = new HttpRequestMessage(method, BuildUri(path, query));
        if (BearerToken is { Length: > 0 } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(body, ApiJson.Options), Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new ApiException($"服务端返回 HTTP {(int)response.StatusCode}");

        var text = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<T>(text, ApiJson.Options)
                     ?? throw new ApiException("服务端返回了无法解析的响应");
        ThrowIfFailed(result.Code, result.Message);
        return result;
    }

    /// <summary>code != 0：业务码 401 先触发回调，再抛 ApiException（携带业务码供调用方分流）。</summary>
    private void ThrowIfFailed(int code, string? message)
    {
        if (code == ErrorCode.Success) return;
        if (code == ErrorCode.Unauthorized) Unauthorized?.Invoke();
        throw new ApiException(code, message ?? $"业务错误 {code}");
    }

    /// <summary>拼 query：空值参数跳过（服务端对空关键字按无过滤处理）。</summary>
    private Uri BuildUri(string path, IDictionary<string, string?>? query)
    {
        var sb = new StringBuilder(BaseUrl).Append(path);
        var first = !path.Contains('?');
        if (query is null) return new Uri(sb.ToString());
        foreach (var (key, value) in query)
        {
            if (string.IsNullOrEmpty(value)) continue;
            sb.Append(first ? '?' : '&')
              .Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value));
            first = false;
        }
        return new Uri(sb.ToString());
    }
}
