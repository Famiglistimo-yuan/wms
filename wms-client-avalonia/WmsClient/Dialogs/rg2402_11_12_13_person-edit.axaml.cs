using Avalonia.Controls;
using WmsClient.ViewModels;

namespace WmsClient.Dialogs;

/// <summary>人员新增 / 修改对话框（程序名 rg2402_11_12_13_person-edit）。保存成功后由 VM 的 Saved 事件关闭并返回 true。</summary>
public partial class PersonEditDialog : Window
{
    public PersonEditDialog()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is PersonEditViewModel vm)
                vm.Saved += () => Close(true);
        };
    }
}
