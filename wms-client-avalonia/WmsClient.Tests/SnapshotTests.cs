using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using WmsClient;
using WmsClient.Controls;
using WmsClient.Services;
using WmsClient.ViewModels;
using WmsClient.Views;

namespace WmsClient.Tests;

/// <summary>
/// 视图快照：把页面在浅色和深色两种主题下各渲染成一张 PNG（输出在测试 bin 目录的 snapshots/ 下）。
/// 目的是捕获运行时 XAML 错误（资源缺失、绑定失败、深色下看不见等）并让布局可被人眼核对；
/// 不做像素断言。CI 环境缺少 Skia 原生依赖时按 Category=Snapshot 过滤掉。
/// </summary>
[Trait("Category", "Snapshot")]
public class SnapshotTests
{
    private static readonly string OutDir = Path.Combine(AppContext.BaseDirectory, "snapshots");

    [Fact]
    public void Render_Login() => Headless.Run(() => SnapBoth(
        () => new LoginView { DataContext = NewProvider().GetRequiredService<LoginViewModel>() }, "01-login"));

    [Fact]
    public void Render_Shell_LoggedIn() => Headless.Run(() =>
    {
        var provider = NewProvider();
        provider.GetRequiredService<SessionService>().Set(new Contracts.LoginResponse
        {
            Token = "snapshot-token", Username = "admin", RealName = "管理员",
            Permissions = ["menu.person.view", "menu.stock.in"],
        });
        var nav = provider.GetRequiredService<NavigationService>();
        nav.GoToShell();
        SnapBoth(() => new ShellView { DataContext = nav.CurrentPage }, "02-shell");
    });

    [Fact]
    public void Render_MessageDialog() => Headless.Run(() => SnapBoth(
        () => new Dialogs.MessageDialog
        {
            DataContext = new MessageDialogViewModel("删除确认", "确定删除人员「张三」（P001）？\n已关联登录账号的人员无法删除。", MessageKind.Warning, isConfirm: true),
        }, "03-confirm"));

    [Fact]
    public void Render_PersonManage_WithRows() => Headless.Run(() =>
    {
        var vm = NewProvider().GetRequiredService<PersonManageViewModel>();
        vm.Rows =
        [
            new(new Contracts.PersonVO { Id = 1, PersonCode = "P001", Name = "张三", Gender = "男", BirthDate = "1990-01-15", IdCard = "110101199001151234", Phone = "13800000000", Hometown = "广东广州", Address = "天河区某路 1 号", Remark = "" }),
            new(new Contracts.PersonVO { Id = 2, PersonCode = "P002", Name = "李四", Gender = "女", BirthDate = "1985-07-08", IdCard = "110101198507084326", Phone = "13900000000", Hometown = "湖南长沙", Address = "岳麓区某路 2 号", Remark = "仓管员" }),
            new(new Contracts.PersonVO { Id = 3, PersonCode = "P003", Name = "王五", Gender = "男", BirthDate = null, IdCard = "", Phone = "", Hometown = "", Address = "", Remark = "" }),
        ];
        vm.StatusMessage = "共 3 条";
        SnapBoth(() => new PersonManageView { DataContext = vm }, "04-person-manage");
    });

    [Fact]
    public void Render_PersonEditDialog() => Headless.Run(() =>
    {
        var vm = NewProvider().GetRequiredService<PersonEditViewModel>();
        vm.Init(new Contracts.PersonVO { Id = 1, PersonCode = "P001", Name = "张三", Gender = "男", BirthDate = "1990-01-15", IdCard = "110101199001151234", Phone = "13800000000", Hometown = "广东广州", Address = "天河区某路 1 号" });
        SnapBoth(() => new Dialogs.PersonEditDialog { DataContext = vm }, "05-person-edit");
    });

    [Fact]
    public void Render_MaterialManage_EmptyState() => Headless.Run(() =>
    {
        var vm = NewProvider().GetRequiredService<MaterialManageViewModel>();
        vm.State = ListState.Empty;
        vm.Keyword = "螺丝";
        SnapBoth(() => new MaterialManageView { DataContext = vm }, "06-material-empty");
    });

    [Fact]
    public void Render_StockOut_WithSelection() => Headless.Run(() =>
    {
        var vm = NewProvider().GetRequiredService<StockOutViewModel>();
        var rows = new List<StockIoRow>
        {
            new(new Contracts.MaterialVO { Id = 1, MaterialCode = "M001", Name = "六角螺栓 M8", Spec = "M8×30", Unit = "盒", Stock = 12 }),
            new(new Contracts.MaterialVO { Id = 2, MaterialCode = "M002", Name = "角钢", Spec = "L50×5", Unit = "公斤", Stock = 800.5m }),
            new(new Contracts.MaterialVO { Id = 3, MaterialCode = "M003", Name = "润滑油", Spec = "5W-30 4L", Unit = "升", Stock = 36 }),
        };
        rows[0].IsSelected = true; rows[0].QuantityText = "20";
        rows[1].IsSelected = true; rows[1].QuantityText = "12.5";
        vm.Rows = new System.Collections.ObjectModel.ObservableCollection<StockIoRow>(rows);
        vm.Pager.Total = 53;
        vm.SelectedRows.Add(rows[0]); vm.SelectedRows.Add(rows[1]);
        vm.SelectedCount = 2; vm.SummaryText = "32.5"; vm.WarningText = "库存不足：M001";
        vm.StatusMessage = "共 53 条物料，勾选并填写数量后提交";
        vm.Handlers = new([new Contracts.PersonOptionVO { Id = 7, PersonCode = "P003", RealName = "王五" }]);
        SnapBoth(() => new StockOutView { DataContext = vm }, "07-stock-out");
    });

    [Fact]
    public void Render_OrderDetailDialog() => Headless.Run(() =>
    {
        var vm = new OrderDetailViewModel(new Contracts.OrderDetailVO
        {
            Order = new Contracts.OrderVO { OrderNo = "OUT20260101007", OrderType = "OUT", OrderDate = "2026-01-01", OperatorName = "管理员", HandlerName = "王五", Remark = "车间领用" },
            Items =
            [
                new Contracts.OrderItemVO { MaterialCode = "M001", MaterialName = "六角螺栓 M8", Spec = "M8×30", Unit = "盒", Quantity = 2 },
                new Contracts.OrderItemVO { MaterialCode = "M002", MaterialName = "角钢", Spec = "L50×5", Unit = "公斤", Quantity = 12.5m },
            ],
        });
        SnapBoth(() => new Dialogs.OrderDetailDialog { DataContext = vm }, "08-order-detail");
    });

    [Fact]
    public void Render_UserGrant_WithMatrix() => Headless.Run(() =>
    {
        var provider = NewProvider();
        provider.GetRequiredService<SessionService>().Set(new Contracts.LoginResponse
        {
            Token = "snapshot-token", Username = "admin", RealName = "管理员", Permissions = ["menu.auth.grant"],
        });
        var vm = provider.GetRequiredService<UserGrantViewModel>();
        foreach (var u in new[]
                 {
                     new Contracts.UserVO { Id = 1, Username = "admin", PersonCode = "P001", RealName = "管理员", Status = 1 },
                     new Contracts.UserVO { Id = 2, Username = "zhangsan", PersonCode = "P002", RealName = "张三", Status = 1 },
                 })
            vm.Users.Add(u);
        vm.SelectedUser = null;
        vm.Permissions.Clear();
        foreach (var p in new[]
                 {
                     new Contracts.PermissionVO { Id = 10, PermCode = "menu.person.view", PermName = "人员档案查看" },
                     new Contracts.PermissionVO { Id = 11, PermCode = "menu.person.add", PermName = "人员档案新增" },
                     new Contracts.PermissionVO { Id = 20, PermCode = "menu.stock.in", PermName = "进仓录入" },
                     new Contracts.PermissionVO { Id = 30, PermCode = "menu.auth.grant", PermName = "用户授权" },
                 })
            vm.Permissions.Add(new PermissionAssignItem(p) { Choice = p.Id is 10 or 20 ? PermissionAssignItem.Allow : PermissionAssignItem.Deny });
        vm.Permissions[3].IsLocked = true;
        vm.IsEditing = true;
        vm.CanSave = true;
        vm.StatusMessage = "正在编辑「zhangsan（张三）」的直接授权";
        SnapBoth(() => new UserGrantView { DataContext = vm }, "09-user-grant");
    });

    [Fact]
    public void Render_StatsFlow_WithChart() => Headless.Run(() =>
    {
        var vm = NewProvider().GetRequiredService<StatsFlowViewModel>();
        var stats = new List<Contracts.MaterialFlowStat>();
        var rnd = new Random(7);
        for (var i = 1; i <= 14; i++)
        {
            var (inn, outq) = (rnd.Next(0, 900), rnd.Next(0, 900));
            stats.Add(new Contracts.MaterialFlowStat { MaterialCode = $"M{i:000}", Name = $"物料{i}", Spec = $"规格{i}", Unit = "件", InQty = inn, OutQty = outq, TotalFlow = inn + outq });
        }
        stats.Add(new Contracts.MaterialFlowStat { MaterialCode = "M900", Name = "呆滞件", Spec = "-", Unit = "件", InQty = 1, OutQty = 0, TotalFlow = 1 });
        stats = stats.OrderByDescending(s => s.TotalFlow).ToList();
        vm.ChartItems = stats.Take(StatsFlowViewModel.MaxChartItems).Select(i => new BarChartItem($"{i.MaterialCode} {i.Name}", i.InQty, i.OutQty)).ToList();
        vm.Items = new(stats.Select(i => new FlowRow(i)));
        vm.TotalIn = stats.Sum(x => x.InQty).ToString(); vm.TotalOut = stats.Sum(x => x.OutQty).ToString();
        vm.RangeText = "1 月 1 日 — 1 月 1 日";
        vm.MinFlowItems = new(stats.Where(x => x.MaterialCode == "M900").Select(i => new MinFlowRow(i)));
        vm.MinFlowCount = 1; vm.MinFlowCaption = "流动量最小的物料";
        vm.StatusMessage = "共 15 种物料";
        SnapBoth(() => new StatsFlowView { DataContext = vm }, "10-stats-flow");
    });

    [Fact]
    public void Render_MoreWindow() => Headless.Run(() =>
        SnapBoth(() => new Dialogs.MoreWindow { DataContext = NewProvider().GetRequiredService<MoreViewModel>() }, "11-more"));

    // ---------------------------------------------------------------- helpers

    private static IServiceProvider NewProvider()
    {
        var dir = Path.Combine(Path.GetTempPath(), "wms-tests-" + Guid.NewGuid().ToString("N"));
        return AppServices.ConfigureServices([])
            .AddSingleton(new TokenStore(dir))
            .BuildServiceProvider();
    }

    /// <summary>浅色、深色各渲染一张：&lt;name&gt;.png 与 &lt;name&gt;-dark.png。窗口类每次新建实例。</summary>
    private static void SnapBoth(Func<Control> factory, string name)
    {
        var app = Application.Current!;
        var saved = app.RequestedThemeVariant;
        try
        {
            app.RequestedThemeVariant = ThemeVariant.Light;
            Snap(factory(), 1100, 720, name + ".png");
            app.RequestedThemeVariant = ThemeVariant.Dark;
            Snap(factory(), 1100, 720, name + "-dark.png");
        }
        finally
        {
            app.RequestedThemeVariant = saved;
        }
    }

    private static void Snap(Control view, int width, int height, string name)
    {
        if (view is Window window)
        {
            window.Show();
            Save(window.CaptureRenderedFrame(), name);
            window.Close();
            return;
        }
        var host = new Window { Width = width, Height = height, Content = view };
        host.Show();
        Save(host.CaptureRenderedFrame(), name);
        host.Close();
    }

    private static void Save(Avalonia.Media.Imaging.Bitmap? frame, string name)
    {
        Assert.NotNull(frame);
        Directory.CreateDirectory(OutDir);
        frame.Save(Path.Combine(OutDir, name));
    }
}
