namespace WmsClient.ViewModels;

/// <summary>列表三态（对应 JavaFX 版 TableState 的 loading / empty / failed 占位）。</summary>
public enum ListState
{
    /// <summary>有数据，不显示遮罩。</summary>
    Loaded,

    Loading,

    Empty,

    Failed,
}
