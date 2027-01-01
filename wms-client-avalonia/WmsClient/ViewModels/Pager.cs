using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WmsClient.ViewModels;

/// <summary>
/// 分页状态（对应 JavaFX 版 PreviewPager / 两个面板各自的手写分页）：上一页 / 下一页 / 每页条数 / 跳页。
/// 本地分页与服务端分页共用：所有会改变页码或页大小的操作都触发 <see cref="Changed"/>，
/// 由页面决定是重新切片还是重新请求。页大小上限 50，与 JavaFX 版一致。
/// </summary>
public sealed partial class Pager : ObservableObject
{
    private static readonly int[] SizeOptions = [10, 20, 30, 50];

    /// <summary>每页条数候选（编译绑定只认实例成员）。</summary>
    public int[] PageSizeOptions => SizeOptions;

    public const int MaxPageSize = 50;

    public Pager(int pageSize = 20) => _pageSize = pageSize;

    [ObservableProperty] private int _page = 1;

    [ObservableProperty] private int _pageSize;

    [ObservableProperty] private long _total;

    /// <summary>跳页输入框。</summary>
    [ObservableProperty] private string _jumpText = "";

    public int TotalPages => Math.Max(1, (int)((Total + PageSize - 1) / PageSize));

    /// <summary>页码 / 页大小变化后页面应重新取数。</summary>
    public event Func<Task>? Changed;

    /// <summary>总数变化时页码贴边钳位（不发 Changed）。</summary>
    partial void OnTotalChanged(long value)
    {
        OnPropertyChanged(nameof(TotalPages));
        Page = Math.Clamp(Page, 1, TotalPages);
        NotifyButtons();
    }

    partial void OnPageSizeChanged(int value)
    {
        OnPropertyChanged(nameof(TotalPages));
        Page = 1;
        Fire();
    }

    partial void OnPageChanged(int value)
    {
        JumpText = value.ToString();
        NotifyButtons();
    }

    private bool CanGoPrev() => Page > 1;

    private bool CanGoNext() => Page < TotalPages;

    [RelayCommand(CanExecute = nameof(CanGoPrev))]
    private void GoPrev()
    {
        Page--;
        Fire();
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void GoNext()
    {
        Page++;
        Fire();
    }

    /// <summary>跳到输入页，钳位 1..总页数；非法输入回第 1 页。</summary>
    [RelayCommand]
    private void Jump()
    {
        var target = int.TryParse(JumpText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? Math.Clamp(n, 1, TotalPages)
            : 1;
        Page = target;
        Fire();
    }

    private void NotifyButtons()
    {
        GoPrevCommand.NotifyCanExecuteChanged();
        GoNextCommand.NotifyCanExecuteChanged();
    }

    private void Fire()
    {
        if (Changed is { } handler) _ = handler();
    }
}
