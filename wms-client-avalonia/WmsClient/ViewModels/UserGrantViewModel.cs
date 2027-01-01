using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>授权矩阵的一行：某权限项对选中用户是允许还是禁止。锁定行只能允许。</summary>
public sealed partial class PermissionAssignItem(PermissionVO perm) : ObservableObject
{
    public const string Allow = "允许";
    public const string Deny = "禁止";

    private static readonly string[] BothChoices = [Allow, Deny];
    private static readonly string[] AllowOnly = [Allow];

    public PermissionVO Perm { get; } = perm;

    public string PermName => Perm.PermName ?? "";
    public string PermCode => Perm.PermCode ?? "";

    [ObservableProperty] private string _choice = Allow;

    [ObservableProperty] private bool _isLocked;

    /// <summary>锁定行（管理员 / 当前用户的关键权限）下拉里只有「允许」。</summary>
    public string[] Choices => IsLocked ? AllowOnly : BothChoices;

    public long PermId => Perm.Id;

    partial void OnIsLockedChanged(bool value)
    {
        OnPropertyChanged(nameof(Choices));
        if (value) Choice = Allow;
    }

    /// <summary>开关绑定用：true = 允许。</summary>
    public bool IsAllowed
    {
        get => Choice == Allow;
        set => Choice = value ? Allow : Deny;
    }

    partial void OnChoiceChanged(string value) => OnPropertyChanged(nameof(IsAllowed));
}

/// <summary>
/// 用户直接授权（FR-4-3 / FR-4-6）：左侧用户列表，右侧逐权限项允许 / 禁止，保存为全量覆盖，不影响其他用户。
/// 防护与 JavaFX 版一致：管理员恒全允许不可改；当前登录用户的「用户管理」「用户授权」两项不可设为禁止。
/// </summary>
public sealed partial class UserGrantViewModel : ViewModelBase, IPageActivatable
{
    private readonly ApiClient _api;
    private readonly DialogService _dialogs;
    private readonly SessionService _session;
    private List<PermissionVO> _allPermissions = [];

    public UserGrantViewModel(ApiClient api, DialogService dialogs, SessionService session)
    {
        _api = api;
        _dialogs = dialogs;
        _session = session;
    }

    public override string Title => "用户授权";

    public ObservableCollection<UserVO> Users { get; } = [];

    public ObservableCollection<PermissionAssignItem> Permissions { get; } = [];

    [ObservableProperty] private UserVO? _selectedUser;

    [ObservableProperty] private string _keyword = "";

    [ObservableProperty] private string _statusMessage = "点击「刷新」加载用户和权限";

    /// <summary>加载期间锁定编辑，防止旧权限集被误保存。</summary>
    [ObservableProperty] private bool _isEditing = true;

    /// <summary>选中管理员的保存按钮禁用。</summary>
    [ObservableProperty] private bool _canSave = true;

    public Task ActivateAsync() => ReloadAsync();

    [RelayCommand]
    public async Task ReloadAsync()
    {
        await LoadUsersAsync();
        try
        {
            _allPermissions = await _api.GetListAsync<PermissionVO>("/api/roles/permissions");
            StatusMessage = $"{StatusMessage}，{_allPermissions.Count} 项权限";
        }
        catch (Exception ex)
        {
            await _dialogs.ErrorAsync("加载权限失败：" + Format.Error(ex));
        }
    }

    /// <summary>按关键字刷新用户列表；过滤后清空右侧，避免旧选中用户的权限残留被误保存。</summary>
    private async Task LoadUsersAsync()
    {
        var query = string.IsNullOrEmpty(Keyword) ? null
            : new Dictionary<string, string?> { ["keyword"] = Keyword.Trim() };
        try
        {
            Users.Clear();
            foreach (var u in await _api.GetListAsync<UserVO>("/api/users", query))
                Users.Add(u);
            SelectedUser = null;
            Permissions.Clear();
            IsEditing = true;
            StatusMessage = $"已加载 {Users.Count} 个用户"
                            + (string.IsNullOrEmpty(Keyword) ? "" : $"（关键字「{Keyword.Trim()}」，点击用户加载其权限）");
        }
        catch (Exception ex)
        {
            await _dialogs.ErrorAsync("加载用户失败：" + Format.Error(ex));
        }
    }

    [RelayCommand]
    private async Task SearchUsersAsync() => await LoadUsersAsync();

    private async Task OnSelectedUserChangedAsync(UserVO? user)
    {
        if (user is null) return;
        var targetId = user.Id;
        IsEditing = false;
        CanSave = true;
        Permissions.Clear();
        try
        {
            var vo = await _api.GetAsync<UserPermissionVO>($"/api/users/{targetId}/permissions");
            // 过期响应丢弃：当前选中项已变更则不覆盖
            if (SelectedUser is not { Id: var currentId } || currentId != targetId) return;

            var allowIds = vo.AllowPermIds ?? [];
            var isAdmin = user.IsAdmin;
            var isSelf = user.Username == _session.Current?.Username;
            foreach (var p in _allPermissions)
            {
                var item = new PermissionAssignItem(p)
                {
                    Choice = allowIds.Contains(p.Id) ? PermissionAssignItem.Allow : PermissionAssignItem.Deny,
                    // 管理员恒全允许；当前登录用户的关键权限不可禁止
                    IsLocked = isAdmin
                               || (isSelf && p.PermCode is "menu.auth.grant" or "menu.auth.user"),
                };
                Permissions.Add(item);
            }
            IsEditing = !isAdmin;
            CanSave = !isAdmin;
            StatusMessage = isAdmin
                ? "系统管理员账号权限恒为全部允许，不可修改"
                : $"正在编辑「{user.DisplayName}」的直接授权";
        }
        catch (Exception ex)
        {
            IsEditing = true;
            await _dialogs.ErrorAsync("加载用户权限失败：" + Format.Error(ex));
        }
    }

    partial void OnSelectedUserChanged(UserVO? value)
    {
        if (value is null) return;
        _ = OnSelectedUserChangedAsync(value);
    }

    [RelayCommand]
    private void AllowAll()
    {
        foreach (var item in Permissions) item.Choice = PermissionAssignItem.Allow;
    }

    [RelayCommand]
    private void DenyAll()
    {
        foreach (var item in Permissions)
            if (!item.IsLocked) item.Choice = PermissionAssignItem.Deny;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (SelectedUser is not { } user) { await _dialogs.WarnAsync("请先选择用户"); return; }
        if (user.IsAdmin) { await _dialogs.WarnAsync("系统管理员账号的权限不可修改"); return; }

        var allow = Permissions.Where(i => i.Choice == PermissionAssignItem.Allow).Select(i => i.PermId).ToList();
        var deny = Permissions.Where(i => i.Choice == PermissionAssignItem.Deny).Select(i => i.PermId).ToList();
        if (!await _dialogs.ConfirmAsync(
                $"确定保存用户「{user.Username}」的直接授权吗？允许 {allow.Count} 项，禁止 {deny.Count} 项", "保存授权"))
            return;
        try
        {
            await _api.PostAsync($"/api/users/{user.Id}/permissions", new UserPermissionGrantRequest { Allow = allow, Deny = deny });
            StatusMessage = $"已保存用户「{user.DisplayName}」的直接授权（重新登录或刷新权限后生效）";
        }
        catch (Exception ex)
        {
            await _dialogs.ErrorAsync("保存失败：" + Format.Error(ex));
        }
    }
}
