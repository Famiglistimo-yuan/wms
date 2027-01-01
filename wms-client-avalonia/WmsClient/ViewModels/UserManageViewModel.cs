using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Contracts;
using WmsClient.Dialogs;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>用户表格行；状态可变（启停用后就地刷新）。</summary>
public sealed partial class UserRow(UserVO vo) : ObservableObject
{
    public UserVO Vo { get; } = vo;

    public long Id => Vo.Id;
    public string Username => Vo.Username ?? "";
    public string PersonCode => Vo.PersonCode ?? "";
    public string RealName => Vo.RealName ?? "";
    public bool IsAdmin => Vo.IsAdmin;

    [ObservableProperty] private int _status = vo.Status;

    public bool IsActive => Status == 1;

    public string StatusText => IsActive ? "启用" : "停用";

    partial void OnStatusChanged(int value)
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsActive));
    }
}

/// <summary>用户管理（FR-4-6 入口）：列表 + 新增 / 启停用 / 改口令 / 删除。服务端：/api/users。</summary>
public sealed partial class UserManageViewModel(
    ApiClient api, DialogService dialogs, IServiceProvider provider)
    : ListViewModelBase<UserRow>(api, dialogs, provider)
{
    public override string Title => "用户管理";

    protected override string EntityName => "用户";

    protected override async Task<IEnumerable<UserRow>> LoadCoreAsync()
        => (await Api.GetListAsync<UserVO>("/api/users", Query)).Select(v => new UserRow(v));

    protected override Task DeleteCoreAsync(UserRow row) => Api.DeleteAsync($"/api/users/{row.Id}");

    protected override string DeleteConfirmText(UserRow row) =>
        $"确定删除用户「{row.Username}」吗？其已分配的角色将一并解除，且不可恢复。";

    protected override string? DeleteBlockReason(UserRow row) =>
        row.IsAdmin ? "系统管理员账号不可删除" : null;

    private bool HasUserSelected() => Selected is not null;

    protected override void OnSelectionChanged(UserRow? value)
    {
        ToggleStatusCommand.NotifyCanExecuteChanged();
        ChangePasswordCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        var vm = Provider.GetRequiredService<UserEditViewModel>();
        if (await Dialogs.ShowDialogAsync<UserEditDialog>(vm) == true)
            await LoadCommand.ExecuteAsync(null);
    }

    [RelayCommand(CanExecute = nameof(HasUserSelected))]
    private async Task ToggleStatusAsync()
    {
        if (Selected is not { } row) return;
        if (row.IsAdmin) { await Dialogs.WarnAsync("系统管理员账号不可停用"); return; }

        var newStatus = row.Status == 1 ? 0 : 1;
        var action = newStatus == 1 ? "启用" : "停用";
        if (!await Dialogs.ConfirmAsync($"确定要{action}用户「{row.Username}」吗？", action + "用户")) return;
        try
        {
            await Api.PutAsync($"/api/users/{row.Id}", new UserUpdateRequest { Status = newStatus });
            row.Status = newStatus;
            StatusMessage = $"{action}成功：{row.Username}";
        }
        catch (Exception ex)
        {
            await Dialogs.ErrorAsync($"{action}失败：" + Format.Error(ex));
        }
    }

    /// <summary>重设选中用户口令（admin 亦可，服务端仅锁状态 / 权限）。</summary>
    [RelayCommand(CanExecute = nameof(HasUserSelected))]
    private async Task ChangePasswordAsync()
    {
        if (Selected is not { } row) return;
        var vm = Provider.GetRequiredService<ChangePasswordViewModel>();
        vm.Init(row.Vo);
        if (await Dialogs.ShowDialogAsync<ChangePasswordDialog>(vm) == true)
            StatusMessage = "密码修改成功：" + row.Username;
    }
}
