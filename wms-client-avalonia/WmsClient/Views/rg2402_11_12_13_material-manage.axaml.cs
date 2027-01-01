using Avalonia.Controls;
using Avalonia.Input;
using WmsClient.ViewModels;

namespace WmsClient.Views;

/// <summary>物料档案管理（程序名 rg2402_11_12_13_material-manage）。双击行进入修改。</summary>
public partial class MaterialManageView : UserControl
{
    public MaterialManageView() => InitializeComponent();

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MaterialManageViewModel { Selected: not null } vm)
            vm.EditCommand.Execute(null);
    }
}
