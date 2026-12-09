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

void Shoot(string name, Action setup, Action? after = null)
{
    setup();
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    foreach (var expander in list.GetLogicalDescendants().OfType<Expander>())
        expander.IsExpanded = true;
    Dispatcher.UIThread.RunJobs();
    window.UpdateLayout();
    // 平移/取景要在版式落定之后做,否则量到的坐标还是折叠时的。
    after?.Invoke();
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

// Tier-gated check boxes + the per-kind confirmation panel (2026-11-23). Two things to eyeball:
// effects-safe-locked-zh must show all five boxes greyed at the default safe tier (the box you
// can tick must be a box that would take effect), and confirm-compression-zh must show the new
// multi-line per-kind breakdown without overflowing the 1280x800 window or squeezing the list.
// Earlier scenes persist the tier through the real handler, so every scene must pin the tier it
// wants — otherwise a re-run inherits "material" and the locked shot shows the unlocked state.
void SelectTier(string name)
{
    var tierBox = window.FindControl<ComboBox>("TierBox")!;
    tierBox.SelectedItem = ((System.Collections.IEnumerable)tierBox.Items!).Cast<object>()
        .First(i => ((dynamic)i).Tier.ToString() == name);
}

// The pan scene above left Offset=600; without scrolling back the compression panel sits off-screen.
void ScrollToTop()
{
    ILogical? chain = list;
    while (chain is not null and not DragScrollViewer)
        chain = chain.GetLogicalParent();
    if (chain is DragScrollViewer p)
    {
        p.Offset = default;
        Dispatcher.UIThread.RunJobs();
    }
}

Shoot("effects-safe-locked-zh", () =>
{
    ScrollToTop();
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("skills");
    SelectTier("Material"); // tick everything first, then drop: the boxes must arrive locked AND blank
    foreach (var n in new[] { "CompressTexCheck", "TexDownscaleCheck", "CompressShaderCheck", "MeshLodCheck", "MeshDecimateCheck" })
        window.FindControl<CheckBox>(n)!.IsChecked = true;
    SelectStrategy("CompressThenTemplate");
    SelectTier("Safe");
});
Shoot("effects-material-unlocked-zh", () =>
{
    ScrollToTop();
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("skills");
    SelectStrategy("CompressThenTemplate");
    SelectTier("Material");
    window.FindControl<CheckBox>("CompressTexCheck")!.IsChecked = true;
    window.FindControl<CheckBox>("TexDownscaleCheck")!.IsChecked = true;
    window.FindControl<CheckBox>("CompressShaderCheck")!.IsChecked = true;
});
// shader 白名单:勾选出现、默认折叠;展开后是数百行的全长列表——折叠版式、行宽换行、
// 头行计数与「已剔除」态都只能看图核对。扫描需要整份客户端,出图不等它:等上面的场景
// 把检测/建包落定后,用反射把 _game 置空让自动扫描短路,列表改由内部注入口喂真格式。
var wlSeed = typeof(MainWindow).GetMethod("ShowShaderWhitelistEntries",
    BindingFlags.Instance | BindingFlags.NonPublic)!;
typeof(MainWindow).GetField("_game", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, null);
// 文件名都取自实测表里真有条目的:新译/既有对照/自译(词表)/自译·含未译词元四种来源各来一个。
wlSeed.Invoke(window, new object[]
{
    new List<PsCore.CompressionPlanner.ShaderWhitelistEntry>
    {
        new("metadata/effects/graphs/general/masks/mask_fresnelstatic.fxgraph", 244_000, 32_000),
        new("metadata/effects/spells/commotions/activate_glyph_glow.fxgraph", 150_000, 22_000),
        new("metadata/effects/spells/commotions/add_mask_scrollx3_glimwood.fxgraph", 88_000, 14_000),
        new("metadata/terrain/leagues/abyss/angular_drag.fxgraph", 96_000, 12_000),
        new("metadata/materials/environment/crystaldepth.fxgraph", 128_000, 21_000),
        new("metadata/materials/environment/banners_subsurface.fxgraph", 60_000, 9_000)
    }
});
// 检测落地时真实扫描可能已开跑(它读的是本机整份客户端,分钟级);出图不要它参与——
// 把扫描标志按下去,头行按注入列表显示,否则截图里会出现「扫描中…」和 6 行并存的矛盾状态。
typeof(MainWindow).GetField("_shaderScanning", BindingFlags.Instance | BindingFlags.NonPublic)!
    .SetValue(window, false);
typeof(MainWindow).GetMethod("UpdateShaderWhitelistUi", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(window, null);
void ExpandWhitelistGroups()
{
    // 两级(桶→目录组)一起摊开,否则截图里只有桶头。
    var buckets = (System.Collections.IEnumerable)typeof(MainWindow)
        .GetField("_shaderBuckets", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
    foreach (dynamic b in buckets)
    {
        b.IsExpanded = true;
        foreach (dynamic g in b.Groups)
            g.IsExpanded = true;
    }
}

void EnterWhitelist()
{
    ScrollToTop();
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("skills");
    SelectStrategy("CompressThenTemplate");
    SelectTier("Material");
    window.FindControl<CheckBox>("CompressShaderCheck")!.IsChecked = true;
}

Shoot("effects-shader-wl-folded-zh", EnterWhitelist);
// 展开后类别列表高达两万五千像素,白名单必须平移到位才在视口里;顺便证明它真的跟着整页滚。
void PanToWhitelist()
{
    var box = window.FindControl<Expander>("ShaderWhitelistBox")!;
    ILogical? chain = box;
    while (chain is not null and not DragScrollViewer)
        chain = chain.GetLogicalParent();
    if (chain is not DragScrollViewer page)
        Console.Error.WriteLine("FAIL: 白名单不在整页 DragScrollViewer 里(和类别列表没滚在同一个面上?)");
    else
    {
        var y = box.TranslatePoint(new Point(0, 0), page)?.Y ?? 0;
        page.Offset = new Vector(0, Math.Clamp(page.Offset.Y + y - 70, 0, page.Extent.Height - page.Viewport.Height));
    }
}
Shoot("effects-shader-wl-open-zh", () =>
{
    EnterWhitelist();
    window.FindControl<Expander>("ShaderWhitelistBox")!.IsExpanded = true;
    ExpandWhitelistGroups();
}, PanToWhitelist);
// 头行必须说得清「这张图被玩家剔除了、它这次完全不处理」:拍一张取消勾选后的展开态。
Shoot("effects-shader-wl-unticked-zh", () =>
{
    EnterWhitelist();
    var rowsField = typeof(MainWindow).GetField("_shaderRows",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    var rows = (System.Collections.IEnumerable)rowsField.GetValue(window)!;
    ((dynamic)rows.Cast<object>().Skip(1).First()!).IsSelected = false;
    window.FindControl<Expander>("ShaderWhitelistBox")!.IsExpanded = true;
    ExpandWhitelistGroups();
}, PanToWhitelist);

// 贴图白名单:两级嵌套 + VirtualizingStackPanel 在 headless 里最容易假绿(容器给无限高→虚拟化
// 可能把行算成 0 高,图上看着组展开了但一行都没有)。种一批跨三桶/含长尾合并的真格式数据,
// 逐层展开后必须拍得到行文本和勾选框,才算证明这套嵌套真的画得出来。
void EnterTexture()
{
    ScrollToTop();
    tabs.SelectedIndex = 1; SelectLanguage("zh"); searchBox.Text = ""; SelectGroup("skills");
    SelectStrategy("CompressThenTemplate");
    SelectTier("Material");
    window.FindControl<CheckBox>("CompressTexCheck")!.IsChecked = true;
}
void SeedAndExpandTexture()
{
    typeof(MainWindow).GetField("_game", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, null);
    typeof(MainWindow).GetField("_texScanning", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, false);
    var seed = typeof(MainWindow).GetMethod("SeedTextureRows", BindingFlags.Instance | BindingFlags.NonPublic)!;
    var entries = new List<PsCore.CompressionPlanner.TextureWhitelistEntry>();
    for (var i = 0; i < 8; i++) entries.Add(new($"art/particles/environment_effects/act4/f{i}.dds", 128_000, 64_000));
    entries.Add(new("art/particles/environment_effects/act3/snow.dds", 96_000, 48_000));
    entries.Add(new("art/particles/fxlib/tileables/a.dds", 60_000, 30_000));
    entries.Add(new("art/particles/fxlib/pbr/b.dds", 60_000, 30_000));
    entries.Add(new("art/particles/masters/elreon/x.dds", 40_000, 20_000));
    entries.Add(new("art/particles/loose.dds", 40_000, 20_000));
    seed.Invoke(window, new object[] { entries, false });
    var buckets = (System.Collections.IEnumerable)typeof(MainWindow)
        .GetField("_texBuckets", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
    foreach (dynamic b in buckets)
    {
        b.IsExpanded = true;
        foreach (dynamic g in b.Groups) g.IsExpanded = true;
    }
    window.FindControl<Expander>("TextureWhitelistBox")!.IsExpanded = true;
}
void PanToTexture()
{
    var box = window.FindControl<Expander>("TextureWhitelistBox")!;
    ILogical? chain = box;
    while (chain is not null and not DragScrollViewer) chain = chain.GetLogicalParent();
    if (chain is not DragScrollViewer page) { Console.Error.WriteLine("FAIL: 贴图白名单不在整页滚动面里"); return; }
    var y = box.TranslatePoint(new Point(0, 0), page)?.Y ?? 0;
    page.Offset = new Vector(0, Math.Clamp(page.Offset.Y + y - 70, 0, page.Extent.Height - page.Viewport.Height));
    // 虚拟化在无限高容器里可能一行都不画;数一遍展开后真实渲染出的贴图行(DataContext 在 visual 树上)。
    var leaf = box.GetVisualDescendants().OfType<Control>()
        .Count(c => c.DataContext?.GetType().Name == "TextureWhiteRow");
    if (leaf == 0) Console.Error.WriteLine("FAIL: 贴图白名单两级展开后没有渲染任何行(VirtualizingStackPanel 在嵌套 Expander 里塌成 0?)");
    else Console.Error.WriteLine($"note: 贴图白名单渲染出 {leaf} 个行节点");
}
Shoot("effects-texture-wl-folded-zh", EnterTexture);
Shoot("effects-texture-wl-open-zh", () => { EnterTexture(); SeedAndExpandTexture(); }, PanToTexture);
Shoot("confirm-compression-zh", () =>
{
    // The confirmation panel lives on the Home tab, above the fold if scenes scrolled it: reset
    // every page, not just the Effects one the earlier scenes panned.
    foreach (var p in window.GetLogicalDescendants().OfType<DragScrollViewer>())
        p.Offset = default;
    tabs.SelectedIndex = 0;
    var panel = window.FindControl<Border>("MaterialConfirmPanel")!;
    var text = window.FindControl<TextBlock>("MaterialConfirmText")!;
    text.Text =
        "本次应用将变更 15936 个文件(其中 367 个做渲染压缩:保留视觉、降低负载):\n" +
        "· shader 精简 / graphs simplified: 367\n" +
        "· 贴图·降分辨率 / textures downscaled: 812\n" +
        "· 置空·合法空资源 / blanks → valid empty resource: 14756\n" +
        "· 其它(脚本手术/透明贴图) / other (.ao surgery, transparent dds): 1\n" +
        "其中 3 个无法压缩,回退置空。实验性,需实机验证。 / This apply changes 15936 files " +
        "(367 render-compressed: visuals kept, cheaper to render): breakdown above. 3 of them " +
        "cannot be compressed and fall back to blanking. Experimental — verify in game.";
    panel.IsVisible = true;
});
