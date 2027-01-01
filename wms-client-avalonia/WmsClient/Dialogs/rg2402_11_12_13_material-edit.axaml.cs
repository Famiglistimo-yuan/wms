using Avalonia.Controls;
using WmsClient.ViewModels;

namespace WmsClient.Dialogs;

/// <summary>物料新增 / 修改对话框（程序名 rg2402_11_12_13_material-edit）。</summary>
public partial class MaterialEditDialog : Window
{
    public MaterialEditDialog()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MaterialEditViewModel vm)
                vm.Saved += () => Close(true);
        };
    }
}
