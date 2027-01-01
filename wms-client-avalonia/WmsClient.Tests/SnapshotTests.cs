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

    [Fact]
    public void Render_PersonManage_WithRows()
    {
        Headless.Run(() =>
        {
            var provider = NewProvider();
            var vm = provider.GetRequiredService<PersonManageViewModel>();
            vm.Rows =
            [
                new(new Contracts.PersonVO { Id = 1, PersonCode = "P001", Name = "张三", Gender = "男", BirthDate = "1990-01-15", IdCard = "110101199001151234", Phone = "13800000000", Hometown = "广东广州", Address = "天河区某路 1 号", Remark = "" }),
                new(new Contracts.PersonVO { Id = 2, PersonCode = "P002", Name = "李四", Gender = "女", BirthDate = "1985-07-08", IdCard = "110101198507084326", Phone = "13900000000", Hometown = "湖南长沙", Address = "岳麓区某路 2 号", Remark = "仓管员" }),
                new(new Contracts.PersonVO { Id = 3, PersonCode = "P003", Name = "王五", Gender = "男", BirthDate = null, IdCard = "", Phone = "", Hometown = "", Address = "", Remark = "" }),
            ];
            vm.StatusMessage = "共 3 条";
            Snap(new PersonManageView { DataContext = vm }, 1000, 680, "04-person-manage.png");
        });
    }

    [Fact]
    public void Render_PersonEditDialog()
    {
        Headless.Run(() =>
        {
            var provider = NewProvider();
            var vm = provider.GetRequiredService<PersonEditViewModel>();
            vm.Init(new Contracts.PersonVO { Id = 1, PersonCode = "P001", Name = "张三", Gender = "男", BirthDate = "1990-01-15", IdCard = "110101199001151234", Phone = "13800000000", Hometown = "广东广州", Address = "天河区某路 1 号" });
            var dialog = new Dialogs.PersonEditDialog { DataContext = vm };
            dialog.Show();
            Save(dialog.CaptureRenderedFrame(), "05-person-edit.png");
            dialog.Close();
        });
    }

    [Fact]
    public void Render_MaterialManage_EmptyState()
    {
        Headless.Run(() =>
        {
            var provider = NewProvider();
            var vm = provider.GetRequiredService<MaterialManageViewModel>();
            vm.State = ListState.Empty;
            vm.Keyword = "螺丝";
            Snap(new MaterialManageView { DataContext = vm }, 1000, 680, "06-material-empty.png");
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
