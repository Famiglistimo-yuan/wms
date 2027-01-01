using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WmsClient.Contracts;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>
/// 物料新增 / 修改表单（FR-1-3-2 代码非空、-3 单位可选可输入、-4 库存默认 0）。
/// 编辑模式代码与库存只读：库存变更只能经进出仓存储过程。
/// </summary>
public sealed partial class MaterialEditViewModel : ViewModelBase
{
    private static readonly string[] UnitPresets = ["件", "套", "公斤", "吨", "升", "米", "毫米", "个", "箱", "包"];

    private readonly ApiClient _api;
    private long _id;

    public MaterialEditViewModel(ApiClient api) => _api = api;

    public string[] Units => UnitPresets;

    public bool IsCreate { get; private set; } = true;

    public override string Title => IsCreate ? "新增物料" : "修改物料";

    [ObservableProperty] private string _materialCode = "";
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _spec = "";
    [ObservableProperty] private string _unit = "";
    [ObservableProperty] private string _stock = "0";
    [ObservableProperty] private string _remark = "";

    [ObservableProperty] private string _error = "";

    public bool HasError => !string.IsNullOrEmpty(Error);

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    public event Action? Saved;

    public void Init(MaterialVO? existing)
    {
        IsCreate = existing is null;
        if (existing is not null)
        {
            _id = existing.Id;
            MaterialCode = existing.MaterialCode ?? "";
            Name = existing.Name ?? "";
            Spec = existing.Spec ?? "";
            Unit = existing.Unit ?? "";
            Stock = Format.Decimal(existing.Stock);
            Remark = existing.Remark ?? "";
        }
        OnPropertyChanged(nameof(Title));
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsCreate && string.IsNullOrWhiteSpace(MaterialCode)) { Error = "物料代码不能为空"; return; }
        if (string.IsNullOrWhiteSpace(Name)) { Error = "物料名称不能为空"; return; }
        if (string.IsNullOrWhiteSpace(Unit)) { Error = "请选择或输入计量单位"; return; }

        decimal stock = 0;
        if (!string.IsNullOrWhiteSpace(Stock))
        {
            if (!decimal.TryParse(Stock.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out stock))
            {
                Error = "库存须为数字";
                return;
            }
            if (stock < 0)
            {
                Error = "库存不能为负";
                return;
            }
        }
        Error = "";

        try
        {
            if (IsCreate)
            {
                await _api.PostAsync("/api/materials", new MaterialCreateRequest
                {
                    MaterialCode = MaterialCode.Trim(),
                    Name = Name.Trim(),
                    Spec = Spec.Trim(),
                    Unit = Unit.Trim(),
                    Stock = stock,
                    Remark = Remark.Trim(),
                });
            }
            else
            {
                await _api.PutAsync($"/api/materials/{_id}", new MaterialUpdateRequest
                {
                    Name = Name.Trim(),
                    Spec = Spec.Trim(),
                    Unit = Unit.Trim(),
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
