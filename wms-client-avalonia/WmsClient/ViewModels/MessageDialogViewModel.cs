using Avalonia.Media;
using WmsClient.Services;

namespace WmsClient.ViewModels;

/// <summary>MessageDialog 的 VM：标题、正文、图标与是否带取消键。</summary>
public sealed class MessageDialogViewModel : ViewModelBase
{
    public MessageDialogViewModel(string title, string message, MessageKind kind, bool isConfirm)
    {
        Title = title;
        Message = message;
        IsConfirm = isConfirm;
        IconGeometry = Geometry.Parse(kind switch
        {
            MessageKind.Success => Circle("M10.6,16.2 L6.4,12 L7.8,10.6 L10.6,13.4 L16.2,7.8 L17.6,9.2 Z"),
            MessageKind.Warning => "M12,2 L23,21 H1 Z M11,9 H13 V15 H11 Z M11,17 H13 V19 H11 Z",
            MessageKind.Error => Circle("M9.5,8.1 L12,10.6 L14.5,8.1 L15.9,9.5 L13.4,12 L15.9,14.5 L14.5,15.9 L12,13.4 L9.5,15.9 L8.1,14.5 L10.6,12 L8.1,9.5 Z"),
            _ => Circle("M11,10 H13 V17 H11 Z M11,7 H13 V9 H11 Z"),
        });
        IconBrush = new SolidColorBrush(Color.Parse(kind switch
        {
            MessageKind.Success => "#16A34A",
            MessageKind.Warning => "#D97706",
            MessageKind.Error => "#DC2626",
            _ => "#2563EB",
        }));
    }

    public override string Title { get; }
    public string Message { get; }
    public bool IsConfirm { get; }
    public Geometry IconGeometry { get; }
    public IBrush IconBrush { get; }

    /// <summary>圆环 + 内部图形；"F0" = EvenOdd 填充规则，把圆环内部挖空，三种图标共用外壳。</summary>
    private static string Circle(string inner) =>
        $"F0 M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z {inner}";
}
