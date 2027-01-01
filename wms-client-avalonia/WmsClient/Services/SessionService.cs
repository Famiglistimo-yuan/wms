using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>
/// 当前登录会话：内存会话 + ApiClient token + 落盘存档三者同步
/// （对应 JavaFX 版 SessionContext + TokenStore + ApiClient.auth 的组合）。
/// </summary>
public sealed class SessionService
{
    private readonly ApiClient _api;
    private readonly TokenStore _store;

    public SessionService(ApiClient api, TokenStore store)
    {
        _api = api;
        _store = store;
    }

    /// <summary>当前登录响应；未登录为 null。</summary>
    public LoginResponse? Current { get; private set; }

    public bool IsLoggedIn => Current?.Token is { Length: > 0 };

    /// <summary>显示名：优先真实姓名，其次用户名。</summary>
    public string DisplayName => Current?.RealName ?? Current?.Username ?? "未登录";

    /// <summary>权限码判定（FR-4-4 菜单显隐），任一命中即可见。</summary>
    public bool HasAnyPermission(params string[] codes)
        => Current?.Permissions?.Any(codes.Contains) == true;

    /// <summary>登录成功后设置会话并落盘。</summary>
    public void Set(LoginResponse response)
    {
        Current = response;
        _api.BearerToken = response.Token;
        _store.Save(response);
        Changed?.Invoke();
    }

    /// <summary>用 /api/auth/me 的最新权限集覆盖（管理员收回权限后自动同步）。</summary>
    public void Refresh(LoginResponse fresh)
    {
        Current = fresh;
        if (!string.IsNullOrEmpty(fresh.Token)) _api.BearerToken = fresh.Token;
        _store.Save(fresh);
        Changed?.Invoke();
    }

    /// <summary>清空登录态（内存 + token + 落盘）。</summary>
    public void Clear()
    {
        Current = null;
        _api.BearerToken = null;
        _store.Clear();
        Changed?.Invoke();
    }

    /// <summary>启动恢复：有存档则载入并返回 true，调用方随后进主页并异步调 /api/auth/me 校验。</summary>
    public bool TryRestore()
    {
        var saved = _store.Load();
        if (saved?.Token is not { Length: > 0 }) return false;
        Current = saved;
        _api.BearerToken = saved.Token;
        return true;
    }

    /// <summary>
    /// 后台校验 token 并刷新权限集：成功覆盖会话；401 由 ApiClient 的 Unauthorized 回调清态回登录；
    /// 其他异常静默（下次业务请求自然 401 兜底）。
    /// </summary>
    public async Task RefreshFromServerAsync()
    {
        try
        {
            Refresh(await _api.GetAsync<LoginResponse>("/api/auth/me"));
        }
        catch (ApiException)
        {
            // 401 已由全局回调处理；其他业务码不影响当前会话
        }
        catch (Exception)
        {
            // 网络抖动：静默
        }
    }

    /// <summary>会话变更通知（登录、刷新、清除），供菜单与用户标签刷新。</summary>
    public event Action? Changed;
}
