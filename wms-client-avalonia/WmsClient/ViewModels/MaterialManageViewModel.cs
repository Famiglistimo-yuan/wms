using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WmsClient.Contracts;
using WmsClient.Dialogs;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>物料档案管理（FR-1-3）。服务端：GET/POST/PUT/DELETE /api/materials。</summary>
public sealed partial class MaterialManageViewModel(
    ApiClient api, DialogService dialogs, IServiceProvider provider)
    : ListViewModelBase<MaterialRow>(api, dialogs, provider)
{
    public override string Title => "物料档案管理";

    protected override string EntityName => "物料";

    protected override async Task<IEnumerable<MaterialRow>> LoadCoreAsync()
        => (await Api.GetListAsync<MaterialVO>("/api/materials", Query)).Select(v => new MaterialRow(v));

    protected override Task DeleteCoreAsync(MaterialRow row) => Api.DeleteAsync($"/api/materials/{row.Id}");

    protected override string DeleteConfirmText(MaterialRow row) =>
        $"确定删除物料「{row.Name}」（{row.MaterialCode}）？\n已被进出仓单引用的物料无法删除。";

    [RelayCommand]
    private Task CreateAsync() => EditCore(null);

    private bool CanEditSelected() => Selected is not null;

    [RelayCommand(CanExecute = nameof(CanEditSelected))]
    private Task EditAsync() => Selected is { } row ? EditCore(row.Vo) : Task.CompletedTask;

    protected override void OnSelectionChanged(MaterialRow? value) => EditCommand.NotifyCanExecuteChanged();

    private async Task EditCore(MaterialVO? existing)
    {
        var vm = Provider.GetRequiredService<MaterialEditViewModel>();
        vm.Init(existing);
        if (await Dialogs.ShowDialogAsync<MaterialEditDialog>(vm) == true)
            await LoadCommand.ExecuteAsync(null);
    }
}
