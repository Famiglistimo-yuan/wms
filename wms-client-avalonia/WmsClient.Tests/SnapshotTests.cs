using Avalonia.Controls;
using Avalonia.Headless;
using Microsoft.Extensions.DependencyInjection;
using WmsClient;
using WmsClient.Services;
using WmsClient.ViewModels;
using WmsClient.Views;

namespace WmsClient.Tests;

/// <summary>
/// 视图快照：把页面渲染成 PNG（输出在测试 bin 目录的 snapshots/ 下）。
/// 目的是捕获运行时 XAML 错误（资源缺失、绑定失败等）并让布局可被人眼核对；
/// 不做像素断言。
/// </summary>
public class SnapshotTests
{
    private static readonly string OutDir =
        Path.Combine(AppContext.BaseDirectory, "snapshots");

    [Fact]
    public void Render_Login()
    {
        Headless.Run(() =>
        {
            var provider = NewProvider();
            Snap(new LoginView { DataContext = provider.GetRequiredService<LoginViewModel>() }, 1000, 680, "01-login.png");
        });
    }

    [Fact]
    public void Render_Shell_LoggedIn()
    {
        Headless.Run(() =>
        {
            var provider = NewProvider();
            var session = provider.GetRequiredService<SessionService>();
            session.Set(new Contracts.LoginResponse
            {
                Token = "snapshot-token",
                Username = "admin",
                RealName = "管理员",
                Permissions = ["menu.person.view", "menu.stock.in"],
            });
            var nav = provider.GetRequiredService<NavigationService>();
            nav.GoToShell();

            Snap(new ShellView { DataContext = nav.CurrentPage }, 1000, 680, "02-shell.png");
        });
    }

    [Fact]
    public void Render_MessageDialog()
    {
        Headless.Run(() =>
        {
            var dialog = new Dialogs.MessageDialog
            {
                DataContext = new MessageDialogViewModel("删除确认", "确定删除人员「张三」（P001）？\n已关联登录账号的人员无法删除。", MessageKind.Warning, isConfirm: true),
            };
            dialog.Show();
            Save(dialog.CaptureRenderedFrame(), "03-confirm.png");
            dialog.Close();
        });
    }

    private static IServiceProvider NewProvider()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wms-tests-" + Guid.NewGuid().ToString("N"));
        return AppServices.ConfigureServices([])
            .AddSingleton(new TokenStore(dir))
            .BuildServiceProvider();
    }

    private static void Snap(Control view, int width, int height, string name)
    {
        var window = new Window { Width = width, Height = height, Content = view };
        window.Show();
        Save(window.CaptureRenderedFrame(), name);
        window.Close();
    }

    private static void Save(Avalonia.Media.Imaging.Bitmap? frame, string name)
    {
        Assert.NotNull(frame);
        Directory.CreateDirectory(OutDir);
        frame.Save(Path.Combine(OutDir, name));
    }
}
