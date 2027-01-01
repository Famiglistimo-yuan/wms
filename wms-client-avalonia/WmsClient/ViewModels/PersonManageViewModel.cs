using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Contracts;
using WmsClient.Dialogs;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>人员档案管理（FR-1-2）。服务端：GET/POST/PUT/DELETE /api/persons。</summary>
public sealed partial class PersonManageViewModel(
    ApiClient api, DialogService dialogs, IServiceProvider provider)
    : ListViewModelBase<PersonRow>(api, dialogs, provider)
{
    public override string Title => "人员档案管理";

    protected override string EntityName => "人员";

    protected override async Task<IEnumerable<PersonRow>> LoadCoreAsync()
        => (await Api.GetListAsync<PersonVO>("/api/persons", Query)).Select(v => new PersonRow(v));

    protected override Task DeleteCoreAsync(PersonRow row) => Api.DeleteAsync($"/api/persons/{row.Id}");

    protected override string DeleteConfirmText(PersonRow row) =>
        $"确定删除人员「{row.Name}」（{row.PersonCode}）？\n已关联登录账号的人员无法删除。";

    [RelayCommand]
    private Task CreateAsync() => EditCore(null);

    private bool CanEditSelected() => Selected is not null;

    [RelayCommand(CanExecute = nameof(CanEditSelected))]
    private Task EditAsync() => Selected is { } row ? EditCore(row.Vo) : Task.CompletedTask;

    protected override void OnSelectionChanged(PersonRow? value) => EditCommand.NotifyCanExecuteChanged();

    private async Task EditCore(PersonVO? existing)
    {
        var vm = Provider.GetRequiredService<PersonEditViewModel>();
        vm.Init(existing);
        if (await Dialogs.ShowDialogAsync<PersonEditDialog>(vm) == true)
            await LoadCommand.ExecuteAsync(null);
    }
}
