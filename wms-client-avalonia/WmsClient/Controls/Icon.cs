using Avalonia;
using Avalonia.Controls.Documents;

using Avalonia.Media;

namespace WmsClient.Controls;

/// <summary>
/// 线性图标：几何数据来自 Themes/Icons.axaml（Lucide 图标集，ISC 许可），描边跟随 Foreground，默认 16px 正方形。
/// 用法：&lt;controls:Icon Data="{StaticResource Icon.Home}" /&gt;
/// </summary>
public sealed class Icon : Avalonia.Controls.Shapes.Path
{
    public static readonly StyledProperty<double> SizeProperty = AvaloniaProperty.Register<Icon, double>(nameof(Size), 16);

    /// <summary>把继承的 TextElement.Foreground 变成自身属性，XAML 里可直接写 Foreground="..."。</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<Icon>();

    static Icon()
    {
        AffectsMeasure<Icon>(SizeProperty);
        StrokeThicknessProperty.OverrideDefaultValue<Icon>(2.0);
        StrokeLineCapProperty.OverrideDefaultValue<Icon>(PenLineCap.Round);
        StrokeJoinProperty.OverrideDefaultValue<Icon>(PenLineJoin.Round);
        StretchProperty.OverrideDefaultValue<Icon>(Stretch.Uniform);
        WidthProperty.OverrideDefaultValue<Icon>(16.0);
        HeightProperty.OverrideDefaultValue<Icon>(16.0);
    }

    /// <summary>图标边长（正方形）。</summary>
    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>图标颜色（可继承）。</summary>
    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SizeProperty)
        {
            var size = change.GetNewValue<double>();
            Width = size;
            Height = size;
        }
        else if (change.Property == TextElement.ForegroundProperty)
        {
            Stroke = change.GetNewValue<IBrush?>();
        }
    }
}
