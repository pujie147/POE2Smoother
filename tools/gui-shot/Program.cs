// Render the real window to PNG so a layout change can be *looked at*, not just asserted about:
// two rounds of green tests still hid a dead gap in every row and a duplicated English name.
//
//   dotnet run -c Release --project tools/gui-shot -- --pack <pack.json> --out /tmp/shots
//
// Needs Avalonia.Headless + Avalonia.Skia: `Avalonia.Headless` alone registers no rendering
// subsystem and SetupWithoutStarting() throws "No rendering system configured".
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using PsApp;

var argsList = args.ToList();
string Value(string flag, string fallback)
{
    var i = argsList.IndexOf(flag);
    return i >= 0 && i + 1 < argsList.Count ? argsList[i + 1] : fallback;
}

var pack = Value("--pack", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    ".local/share/poe2-smoother/rulepacks/default.json"));
var outDir = Value("--out", "/tmp/pszh/shots");
Directory.CreateDirectory(outDir);
Directory.CreateDirectory(outDir);

// Never write into the player's real settings while taking a screenshot.
Environment.SetEnvironmentVariable("POE2SMOOTHER_HOME", Path.Combine(outDir, "home"));
Directory.CreateDirectory(Path.Combine(outDir, "home"));

AppBuilder.Configure<App>()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .UseSkia()
    .WithInterFont()
    .SetupWithoutStarting();

var window = new MainWindow();
window.Show();
Dispatcher.UIThread.RunJobs();
window.UpdateLayout();

var list = window.FindControl<ItemsControl>("CategoryGroupList")!;
var searchBox = window.FindControl<TextBox>("CategorySearchBox")!;
var groupFilter = window.FindControl<ComboBox>("GroupFilterBox")!;
var languageBox = window.FindControl<ComboBox>("LanguageBox")!;
var tabs = window.GetLogicalDescendants().OfType<TabControl>().First();
var loadPack = typeof(MainWindow).GetMethod("LoadPack", BindingFlags.Instance | BindingFlags.NonPublic)!;

tabs.SelectedIndex = 1;                       // 特效 / Effects
Dispatcher.UIThread.RunJobs();
loadPack.Invoke(window, new object[] { pack });

// A big pack finishes building on a background task, and that completion re-runs RefreshCategories
// — clearing _groups out from under a screenshot mid-loop and silently re-collapsing every expander
// (seen as rows=1 on the last shot). Wait for the build to land before shooting anything.
var status = window.FindControl<TextBlock>("StatusText")!;
for (var i = 0; i < 3000; i++)
{
    Dispatcher.UIThread.RunJobs();
    Thread.Sleep(20);
    var t = status.Text ?? "";
    if (t.Contains("Rule pack built") || t.Contains("规则包已生成") ||
        t.Contains("failed") || t.Contains("失败")) break;
}

Dispatcher.UIThread.RunJobs();
window.UpdateLayout();

void Shoot(string name, Action setup)
{
    setup();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    foreach (var expander in list.GetLogicalDescendants().OfType<Expander>())
        expander.IsExpanded = true;
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();

    var size = new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height);
    using var rtb = new RenderTargetBitmap(size, new Vector(96, 96));
    rtb.Render(window);
    using var fs = File.Create(Path.Combine(outDir, name + ".png"));
    rtb.Save(fs);
    Console.WriteLine($"{name}: {size.Width}x{size.Height} rows={list.GetLogicalDescendants().OfType<CheckBox>().Count()}");
}

static object ItemOf(object? source, string id) =>
    ((System.Collections.IEnumerable)source!).Cast<object>().First(i => ((dynamic)i).Id == id);

var styleBox = window.FindControl<ComboBox>("BlankStyleBox")!;

void SelectLanguage(string id) => languageBox.SelectedItem = ItemOf(languageBox.ItemsSource, id);
void SelectGroup(string id) => groupFilter.SelectedItem = ItemOf(groupFilter.ItemsSource, id);
// The panel is named by its enum member, not an Id — and only a compression-containing strategy shows it.
void SelectStrategy(string name) =>
    styleBox.SelectedItem = ((System.Collections.IEnumerable)styleBox.Items!)
        .Cast<object>()
        .First(i => i.GetType().Name == "WriteStrategyItem" && ((object)((dynamic)i).Strategy).ToString() == name);

Shoot("skills-zh", () =>
{
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("skills");
});
Shoot("skills-mixed-zh", () =>
{
    tabs.SelectedIndex = 1; SelectLanguage("zh"); SelectGroup("skills"); searchBox.Text = "crossbow";
});
Shoot("env-zh", () =>
{
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("environment");
});
Shoot("mtx-en", () =>
{
    tabs.SelectedIndex = 1; SelectLanguage("en"); searchBox.Text = ""; SelectGroup("mtx");
});
Shoot("home-zh", () => tabs.SelectedIndex = 0);
// 遗留 bundle 面板平时藏着(只在"bundle 在、状态不在"时出现),所以强制显示它来验版式:
// 那段中英双语说明最长,能不能把主页挤变形只能看图,不能猜。
Shoot("home-orphan-zh", () =>
{
    tabs.SelectedIndex = 0;
    var panel = window.FindControl<Border>("OrphanBundlePanel")!;
    panel.IsVisible = true;
    window.FindControl<TextBlock>("OrphanBundleText")!.Text =
        "发现 1 个遗留自定义 bundle,但没有状态文件(0.bundle.bin) / 1 leftover custom bundle file(s), no state file";
    window.FindControl<TextBlock>("OrphanCleanResult")!.Text =
        "删了 0 个,但仍有 1 个被 index 引用,说明客户端里还有生效的补丁 / removed 0, but 1 is still referenced";
});
// 忽略列表页:回退成单栏以后,版式只能看图核对 —— 提示语会不会被截、三个按钮还在不在一行、
// 文本框有没有把窗口撑出一个空档。断言管不了这些。
Shoot("ignore-zh", () => tabs.SelectedIndex = 2);
// 特效页 + 可见的渲染压缩面板:旧版式里这块一出现就把类别勾选挤扁,现在改成了整页滚动。
// 必须带着 CompressionPanel 出图核对:列表不再被压、整页有滚动条、长段双语提示仍在窗口宽换行。
Shoot("effects-compress-zh", () =>
{
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("skills");
    SelectStrategy("CompressionOnly");
});
// 再拍一张平移 600px 后的。Avalonia 的隐式主题按「精确类型」匹配:DragScrollViewer 忘挂
// StyleKeyOverride 时拿不到 ScrollContentPresenter,内容照样画出去、还不裁剪——第一张 PNG
// 看着完全正常,实则谁也滚不动、滚动条也不存在(11-21 那次「可滑动窗口全部消失」的教训)。
// 平移图能拍到靠下的行,才算证明这一页真的在滚。
{
    ILogical? chain = list;
    while (chain is not null and not DragScrollViewer)
        chain = chain.GetLogicalParent();
    if (chain is not DragScrollViewer page)
        Console.Error.WriteLine("FAIL: 类别列表不在整页 DragScrollViewer 里,页面根本没合成一个滚动面");
    else if (page.Extent.Height <= page.Viewport.Height)
        Console.Error.WriteLine($"FAIL: 内容不超高,没东西可滚 (ext={page.Extent.Height:F0} vp={page.Viewport.Height:F0})");
    else
    {
        page.Offset = new Vector(0, 600);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        var psize = new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height);
        using var prt = new RenderTargetBitmap(psize, new Vector(96, 96));
        prt.Render(window);
        using var pfs = File.Create(Path.Combine(outDir, "effects-compress-panned.png"));
        prt.Save(pfs);
        Console.WriteLine($"effects-compress-panned: off={page.Offset.Y:F0} ext={page.Extent.Height:F0}");
    }
}
