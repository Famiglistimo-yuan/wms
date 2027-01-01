using Avalonia.Controls;
using Avalonia.Input;
using WmsClient.ViewModels;

namespace WmsClient.Views;

/// <summary>人员档案管理（程序名 rg2402_11_12_13_person-manage）。双击行进入修改。</summary>
public partial class PersonManageView : UserControl
{
    public PersonManageView() => InitializeComponent();

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is PersonManageViewModel { Selected: not null } vm)
            vm.EditCommand.Execute(null);
    }
}
