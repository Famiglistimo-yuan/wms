using Avalonia.Controls;
using WmsClient.ViewModels;

namespace WmsClient.Dialogs;

/// <summary>新增用户对话框（程序名 rg2402_11_12_13_user-edit）。打开时异步拉取人员选项。</summary>
public partial class UserEditDialog : Window
{
    public UserEditDialog()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            if (DataContext is UserEditViewModel vm) _ = vm.InitAsync();
        };
        DataContextChanged += (_, _) =>
        {
            if (DataContext is UserEditViewModel vm)
                vm.Saved += () => Close(true);
        };
    }
}
