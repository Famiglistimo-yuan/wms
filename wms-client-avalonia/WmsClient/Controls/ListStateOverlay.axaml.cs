using Avalonia;
using Avalonia.Controls;
using WmsClient.ViewModels;

namespace WmsClient.Controls;

/// <summary>列表三态遮罩：State 非 Loaded 时盖住内容区（加载中 / 空 / 失败各有图标）。</summary>
public partial class ListStateOverlay : UserControl
{
    public static readonly StyledProperty<ListState> StateProperty =
        AvaloniaProperty.Register<ListStateOverlay, ListState>(nameof(State));

    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<ListStateOverlay, string?>(nameof(Message));

    private static readonly DirectProperty<ListStateOverlay, bool> IsOverlayVisibleProperty =
        AvaloniaProperty.RegisterDirect<ListStateOverlay, bool>(nameof(IsOverlayVisible), o => o.State != ListState.Loaded);

    private static readonly DirectProperty<ListStateOverlay, bool> IsLoadingProperty =
        AvaloniaProperty.RegisterDirect<ListStateOverlay, bool>(nameof(IsLoading), o => o.State == ListState.Loading);

    private static readonly DirectProperty<ListStateOverlay, bool> IsEmptyProperty =
        AvaloniaProperty.RegisterDirect<ListStateOverlay, bool>(nameof(IsEmpty), o => o.State == ListState.Empty);

    private static readonly DirectProperty<ListStateOverlay, bool> IsFailedProperty =
        AvaloniaProperty.RegisterDirect<ListStateOverlay, bool>(nameof(IsFailed), o => o.State == ListState.Failed);

    public ListStateOverlay() => InitializeComponent();

    public ListState State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public bool IsOverlayVisible => GetValue(IsOverlayVisibleProperty);

    public bool IsLoading => GetValue(IsLoadingProperty);

    public bool IsEmpty => GetValue(IsEmptyProperty);

    public bool IsFailed => GetValue(IsFailedProperty);

    /// <summary>State 变化时手动通知派生 DirectProperty（它们没有自己的存储）。</summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != StateProperty) return;
        var oldState = change.GetOldValue<ListState>();
        var newState = change.GetNewValue<ListState>();
        RaisePropertyChanged(IsOverlayVisibleProperty, oldState != ListState.Loaded, newState != ListState.Loaded);
        RaisePropertyChanged(IsLoadingProperty, oldState == ListState.Loading, newState == ListState.Loading);
        RaisePropertyChanged(IsEmptyProperty, oldState == ListState.Empty, newState == ListState.Empty);
        RaisePropertyChanged(IsFailedProperty, oldState == ListState.Failed, newState == ListState.Failed);
    }
}
