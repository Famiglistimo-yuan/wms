using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Contracts;
using WmsClient.Dialogs;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>
/// 登录页（FR-4-5）：客户端正则预校验 → 公钥加密口令 → POST /api/auth/login → 成功写会话进主界面。
/// 服务端换钥返回 422 时刷新公钥自动重试一次（ADR-011 自愈路径）。
/// </summary>
public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private readonly RsaService _rsa;
    private readonly SessionService _session;
    private readonly NavigationService _nav;
    private readonly IServiceProvider _provider;

    public LoginViewModel(ApiClient api, RsaService rsa, SessionService session,
        NavigationService nav, IServiceProvider provider)
    {
        _api = api;
        _rsa = rsa;
        _session = session;
        _nav = nav;
        _provider = provider;
    }

    public override string Title => "登录";

    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _errorMessage = "";

    /// <summary>口令是否掩码显示。</summary>
    [ObservableProperty] private bool _isPasswordHidden = true;

    /// <summary>TextBox.PasswordChar：隐藏时实心圆，显示时 '\0' 不掩码。</summary>
    public char PasswordMask => IsPasswordHidden ? '●' : '\0';

    partial void OnIsPasswordHiddenChanged(bool value) => OnPropertyChanged(nameof(PasswordMask));

    [RelayCommand] private void TogglePassword() => IsPasswordHidden = !IsPasswordHidden;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    [RelayCommand]
    private async Task LoginAsync()
    {
        var username = Username.Trim();
        var password = Password;

        // 客户端正则预校验
        if (!RegexPatterns.Matches(username, RegexPatterns.Username))
        {
            ErrorMessage = "用户名须字母开头，4-30 位字母/数字/下划线";
            return;
        }
        if (!RegexPatterns.Matches(password, RegexPatterns.Password))
        {
            ErrorMessage = "口令须为 6-20 位字母/数字";
            return;
        }
        ErrorMessage = "";

        try
        {
            var response = await LoginCoreAsync(username, password, freshKey: false);
            EnterMain(response);
        }
        catch (ApiException ex) when (ex.Code == ErrorCode.DecryptFailed)
        {
            // 服务端重启换钥：旧公钥缓存失效，重拉后自动重试一次
            try
            {
                var response = await LoginCoreAsync(username, password, freshKey: true);
                EnterMain(response);
            }
            catch (ApiException ex2) { ErrorMessage = ex2.Message; }
            catch (Exception ex2) { ErrorMessage = "网络异常：" + ex2.Message; }
        }
        catch (ApiException ex)
        {
            // 直显服务端文案（如「用户名或口令错误」）
            ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            ErrorMessage = "网络异常：" + ex.Message;
        }
    }

    private async Task<LoginResponse> LoginCoreAsync(string username, string password, bool freshKey)
    {
        var request = new LoginRequest
        {
            Username = username,
            EncryptedPassword = freshKey
                ? await _rsa.EncryptWithFreshKeyAsync(password)
                : await _rsa.EncryptPasswordAsync(password),
        };
        return await _api.PostAsync<LoginResponse>("/api/auth/login", request);
    }

    private void EnterMain(LoginResponse response)
    {
        _session.Set(response);
        _nav.GoToShell();
    }

    /// <summary>「更多」面板：版本、检查更新、服务端连通测试、主题。/api/version 是公开接口，登录前可用。</summary>
    [RelayCommand]
    private void More() => _provider.GetRequiredService<DialogService>()
        .ShowWindow<MoreWindow>(_provider.GetRequiredService<MoreViewModel>());
}
