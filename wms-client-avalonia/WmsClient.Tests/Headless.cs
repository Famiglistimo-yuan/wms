using Avalonia;
using Avalonia.Headless;
using Avalonia.Skia;
using WmsClient;

namespace WmsClient.Tests;

/// <summary>无头 Avalonia 会话：真实 Skia 渲染（UseHeadlessDrawing=false），用于把视图渲染成 PNG 核对布局。</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public static class Headless
{
    public static readonly HeadlessUnitTestSession Session =
        HeadlessUnitTestSession.StartNew(typeof(TestAppBuilder));

    /// <summary>在 UI 线程上执行并等待完成。</summary>
    public static void Run(Action action) =>
        Session.Dispatch(action, CancellationToken.None).GetAwaiter().GetResult();
}
