using Avalonia.Controls;
using Avalonia.Input;
using WmsClient.ViewModels;

namespace WmsClient.Views;

/// <summary>进出仓单查询（程序名 rg2402_11_12_13_stock-order-query）。双击行查看详情。</summary>
public partial class StockOrderQueryView : UserControl
{
    public StockOrderQueryView() => InitializeComponent();

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is StockOrderQueryViewModel { Selected: not null } vm)
            vm.DetailCommand.Execute(null);
    }
}
