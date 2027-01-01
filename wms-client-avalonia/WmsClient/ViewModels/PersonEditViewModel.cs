using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>人员新增 / 修改表单（FR-1-2-2 非空、-3 性别下拉、-4 日期控件、-5 身份证正则）。保存成功触发 Saved。</summary>
public sealed partial class PersonEditViewModel : ViewModelBase
{
    private readonly ApiClient _api;
    private long _id;

    public PersonEditViewModel(ApiClient api) => _api = api;

    public string[] Genders { get; } = ["男", "女"];

    public bool IsCreate { get; private set; } = true;

    public override string Title => IsCreate ? "新增人员" : "修改人员";

    [ObservableProperty] private string _personCode = "";
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string? _gender;
    /// <summary>DatePicker.SelectedDate 在 Avalonia 12 中是 DateTimeOffset?，提交时取日期部分转 yyyy-MM-dd。</summary>
    [ObservableProperty] private DateTimeOffset? _birthDate;
    [ObservableProperty] private string _idCard = "";
    [ObservableProperty] private string _phone = "";
    [ObservableProperty] private string _hometown = "";
    [ObservableProperty] private string _address = "";
    [ObservableProperty] private string _remark = "";

    // 仅新增模式：同时创建登录账号
    [ObservableProperty] private bool _isCreateUser;
    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";

    [ObservableProperty] private string _error = "";

    public bool HasError => !string.IsNullOrEmpty(Error);

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    /// <summary>保存成功；对话框订阅后关闭自身。</summary>
    public event Action? Saved;

    /// <summary>existing 为 null 表示新增。</summary>
    public void Init(PersonVO? existing)
    {
        IsCreate = existing is null;
        if (existing is not null)
        {
            _id = existing.Id;
            PersonCode = existing.PersonCode ?? "";
            Name = existing.Name ?? "";
            Gender = existing.Gender;
            BirthDate = DateOnly.TryParse(existing.BirthDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue))
                : null;
            IdCard = existing.IdCard ?? "";
            Phone = existing.Phone ?? "";
            Hometown = existing.Hometown ?? "";
            Address = existing.Address ?? "";
            Remark = existing.Remark ?? "";
        }
        OnPropertyChanged(nameof(Title));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsCreate && string.IsNullOrWhiteSpace(PersonCode)) { Error = "人员代码不能为空"; return; }
        if (string.IsNullOrWhiteSpace(Name)) { Error = "姓名不能为空"; return; }
        if (Gender is null) { Error = "请选择性别"; return; }
        if (!string.IsNullOrEmpty(IdCard) && !RegexPatterns.Matches(IdCard.Trim(), RegexPatterns.IdCard))
        {
            Error = "身份证号须为 18 位，最后一位为数字或 X";
            return;
        }
        if (IsCreate && IsCreateUser)
        {
            if (!RegexPatterns.Matches(Username.Trim(), RegexPatterns.Username)) { Error = "用户名须字母开头，4-30 位字母/数字/下划线"; return; }
            if (!RegexPatterns.Matches(Password, RegexPatterns.Password)) { Error = "口令须为 6-20 位字母/数字"; return; }
        }
        Error = "";

        var birth = BirthDate?.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        try
        {
            if (IsCreate)
            {
                await _api.PostAsync("/api/persons", new PersonCreateRequest
                {
                    PersonCode = PersonCode.Trim(),
                    Name = Name.Trim(),
                    Gender = Gender,
                    BirthDate = birth,
                    IdCard = IdCard.Trim(),
                    Phone = Phone.Trim(),
                    Hometown = Hometown.Trim(),
                    Address = Address.Trim(),
                    Remark = Remark.Trim(),
                    CreateUser = IsCreateUser ? true : null,
                    Username = IsCreateUser ? Username.Trim() : null,
                    Password = IsCreateUser ? Password : null,
                });
            }
            else
            {
                // 空串 = 清空；birthDate 为 null = 不改
                await _api.PutAsync($"/api/persons/{_id}", new PersonUpdateRequest
                {
                    Name = Name.Trim(),
                    Gender = Gender,
                    BirthDate = birth,
                    IdCard = IdCard.Trim(),
                    Phone = Phone.Trim(),
                    Hometown = Hometown.Trim(),
                    Address = Address.Trim(),
                    Remark = Remark.Trim(),
                });
            }
            Saved?.Invoke();
        }
        catch (Exception ex)
        {
            Error = Format.Error(ex);
        }
    }
}
