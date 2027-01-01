using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using WmsClient.ViewModels;

namespace WmsClient.Controls;

/// <summary>进出仓录入共用面板。数量列表头随进 / 出模式变化（列不在可视树里，不能绑定，故代码赋值）。</summary>
public partial class StockIoPanel : UserControl
{
    public StockIoPanel()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ApplyHeader();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        ApplyHeader();
    }

    private void ApplyHeader()
    {
        if (DataContext is StockIoViewModel vm) Grid.Columns[^1].Header = vm.QuantityHeader;
    }
}
