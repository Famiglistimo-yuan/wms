using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace WmsClient.Controls;

/// <summary>柱状图的一组：横轴标签 + 两个系列（进仓 / 出仓）的值。</summary>
public sealed record BarChartItem(string Label, decimal ValueA, decimal ValueB);

/// <summary>
/// 分组柱状图（FR-5-1「图形显示」）：纯 DrawingContext 手绘，不依赖第三方图表库。
/// 系列一蓝色靠左、系列二橙色靠右；纵轴 4 条网格线 + 刻度；横轴标签过密时自动抽稀。
/// </summary>
public sealed class BarChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<BarChartItem>> ItemsProperty =
        AvaloniaProperty.Register<BarChart, IReadOnlyList<BarChartItem>>(nameof(Items), Array.Empty<BarChartItem>());

    public static readonly StyledProperty<string> SeriesANameProperty =
        AvaloniaProperty.Register<BarChart, string>(nameof(SeriesAName), "系列一");

    public static readonly StyledProperty<string> SeriesBNameProperty =
        AvaloniaProperty.Register<BarChart, string>(nameof(SeriesBName), "系列二");

    public static readonly StyledProperty<string> UnitProperty =
        AvaloniaProperty.Register<BarChart, string>(nameof(Unit), "");

    private static readonly IBrush BrushA = new SolidColorBrush(Color.Parse("#3B82F6"));
    private static readonly IBrush BrushB = new SolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush AxisBrush = new SolidColorBrush(Color.Parse("#94A3B8"));
    private static readonly IBrush GridBrush = new SolidColorBrush(Color.Parse("#CBD5E1"));
    private static readonly IBrush TextBrush = new SolidColorBrush(Color.Parse("#475569"));
    private static readonly Typeface Font = new("Segoe UI, PingFang SC, Microsoft YaHei, Arial, sans-serif");

    private const double PadLeft = 56;
    private const double PadRight = 16;
    private const double PadTop = 36;
    private const double PadBottom = 44;

    public IReadOnlyList<BarChartItem> Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public string SeriesAName
    {
        get => GetValue(SeriesANameProperty);
        set => SetValue(SeriesANameProperty, value);
    }

    public string SeriesBName
    {
        get => GetValue(SeriesBNameProperty);
        set => SetValue(SeriesBNameProperty, value);
    }

    /// <summary>纵轴刻度后缀的单位。</summary>
    public string Unit
    {
        get => GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    static BarChart()
    {
        AffectsRender<BarChart>(ItemsProperty, SeriesANameProperty, SeriesBNameProperty, UnitProperty);
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        context.FillRectangle(Brushes.Transparent, bounds);

        var items = Items;
        var plot = new Rect(PadLeft, PadTop, Math.Max(1, bounds.Width - PadLeft - PadRight), Math.Max(1, bounds.Height - PadTop - PadBottom));

        // 图例
        DrawLegend(context, 12, 12, BrushA, SeriesAName);
        DrawLegend(context, 132, 12, BrushB, SeriesBName);

        if (items.Count == 0)
        {
            DrawText(context, "暂无数据", plot.Center.X, plot.Center.Y, 14, TextBrush, center: true);
            return;
        }

        var max = items.Max(i => Math.Max(i.ValueA, i.ValueB));
        var top = NiceCeiling(max);
        if (top <= 0) top = 1;

        // 网格与刻度：小数值用整数刻度，大数值四等分
        var divisions = top <= 5 ? (int)top : 4;
        if (divisions < 1) divisions = 1;
        for (var g = 0; g <= divisions; g++)
        {
            var y = plot.Bottom - plot.Height * g / divisions;
            context.DrawLine(new Pen(GridBrush, g == 0 ? 1 : 0.5), new Point(plot.Left, y), new Point(plot.Right, y));
            var label = FormatTick(top * g / divisions) + Unit;
            DrawText(context, label, plot.Left - 8, y, 11, TextBrush, right: true, vcenter: true);
        }

        // 全部为 0：柱子不可见，给出明确提示
        if (max <= 0)
            DrawText(context, "区间内无进出仓流量", plot.Center.X, plot.Center.Y, 14, TextBrush, center: true);

        // 柱：每组两个
        var groupWidth = plot.Width / items.Count;
        var barWidth = Math.Max(2, Math.Min(28, groupWidth * 0.36));
        var labelStride = (int)Math.Ceiling(items.Count * 70.0 / plot.Width);   // 标签抽稀：每个约 70px
        for (var i = 0; i < items.Count; i++)
        {
            var cx = plot.Left + groupWidth * (i + 0.5);
            DrawBar(context, cx - barWidth / 2 - 1, plot, items[i].ValueA, top, BrushA, barWidth);
            DrawBar(context, cx + barWidth / 2 + 1, plot, items[i].ValueB, top, BrushB, barWidth);

            if (i % labelStride != 0) continue;
            var truncated = items[i].Label.Length > 10 ? items[i].Label[..10] + "…" : items[i].Label;
            DrawText(context, truncated, cx, plot.Bottom + 6, 10, TextBrush, center: true);
        }
    }

    private static void DrawBar(DrawingContext context, double centerX, Rect plot, decimal value, decimal top, IBrush brush, double width)
    {
        var h = (double)(value / top) * plot.Height;
        if (h <= 0) return;
        var rect = new Rect(centerX - width / 2, plot.Bottom - h, width, h);
        context.FillRectangle(brush, rect, 2f);
    }

    private static void DrawLegend(DrawingContext context, double x, double y, IBrush brush, string text)
    {
        context.FillRectangle(brush, new Rect(x, y, 12, 12), 2);
        DrawText(context, text, x + 18, y + 6, 12, TextBrush, vcenter: true);
    }

    private static void DrawText(DrawingContext context, string text, double x, double y, double size, IBrush brush,
        bool center = false, bool right = false, bool vcenter = false)
    {
        var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, brush);
        var w = ft.Width;
        var h = ft.Height;
        var origin = new Point(right ? x - w : center ? x - w / 2 : x, vcenter ? y - h / 2 : y);
        context.DrawText(ft, origin);
    }

    /// <summary>纵轴上限取「好看的数」：1 / 2 / 5 × 10ⁿ。</summary>
    private static decimal NiceCeiling(decimal value)
    {
        if (value <= 0) return 1;
        var exp = Math.Floor(Math.Log10((double)value));
        var scale = (decimal)Math.Pow(10, exp);
        var fraction = value / scale;
        return (fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10) * scale;
    }

    private static string FormatTick(decimal value) =>
        value == decimal.Truncate(value) ? ((long)value).ToString(CultureInfo.InvariantCulture) : value.ToString("0.###", CultureInfo.InvariantCulture);
}
