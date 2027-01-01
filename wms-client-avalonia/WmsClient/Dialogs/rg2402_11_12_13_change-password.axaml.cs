using Avalonia.Controls;
using WmsClient.ViewModels;

namespace WmsClient.Dialogs;

/// <summary>修改口令对话框（程序名 rg2402_11_12_13_change-password）。</summary>
public partial class ChangePasswordDialog : Window
{
    public ChangePasswordDialog()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is ChangePasswordViewModel vm)
                vm.Saved += () => Close(true);
        };
    }
}
