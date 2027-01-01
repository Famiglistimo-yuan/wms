using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>新增用户表单：用户名 + 关联人员（下拉，/api/users/person-options）+ 初始口令。失败时留在弹窗内提示。</summary>
public sealed partial class UserEditViewModel : ViewModelBase
{
    private readonly ApiClient _api;

    public UserEditViewModel(ApiClient api) => _api = api;

    public override string Title => "新增用户";

    public ObservableCollection<PersonOptionVO> PersonOptions { get; } = [];

    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private PersonOptionVO? _selectedPerson;
    [ObservableProperty] private string _error = "";
    [ObservableProperty] private bool _loadingOptions;

    public bool HasError => !string.IsNullOrEmpty(Error);

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    public event Action? Saved;

    public async Task InitAsync()
    {
        LoadingOptions = true;
        try
        {
            PersonOptions.Clear();
            foreach (var p in await _api.GetListAsync<PersonOptionVO>("/api/users/person-options"))
                PersonOptions.Add(p);
        }
        catch (Exception ex)
        {
            Error = "加载人员选项失败：" + Format.Error(ex);
        }
        finally
        {
            LoadingOptions = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!RegexPatterns.Matches(Username.Trim(), RegexPatterns.Username)) { Error = "用户名须字母开头，4-30 位字母/数字/下划线"; return; }
        if (SelectedPerson is null) { Error = "请选择关联人员"; return; }
        if (!RegexPatterns.Matches(Password, RegexPatterns.Password)) { Error = "口令须为 6-20 位字母/数字"; return; }
        Error = "";
        try
        {
            await _api.PostAsync("/api/users", new UserCreateRequest
            {
                Username = Username.Trim(),
                PersonId = SelectedPerson.Id,
                Password = Password,
            });
            Saved?.Invoke();
        }
        catch (Exception ex)
        {
            Error = Format.Error(ex);
        }
    }
}

/// <summary>修改口令表单：新口令 + 确认。</summary>
public sealed partial class ChangePasswordViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private long _userId;

    public ChangePasswordViewModel(ApiClient api) => _api = api;

    public override string Title => "修改口令";

    [ObservableProperty] private string _target = "";
    [ObservableProperty] private string _newPassword = "";
    [ObservableProperty] private string _confirm = "";
    [ObservableProperty] private string _error = "";

    public bool HasError => !string.IsNullOrEmpty(Error);

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    public event Action? Saved;

    public void Init(UserVO user)
    {
        _userId = user.Id;
        Target = user.DisplayName;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!RegexPatterns.Matches(NewPassword, RegexPatterns.Password)) { Error = "口令须为 6-20 位字母/数字"; return; }
        if (NewPassword != Confirm) { Error = "两次输入的口令不一致"; return; }
        Error = "";
        try
        {
            await _api.PutAsync($"/api/users/{_userId}", new UserUpdateRequest { Password = NewPassword });
            Saved?.Invoke();
        }
        catch (Exception ex)
        {
            Error = Format.Error(ex);
        }
    }
}
