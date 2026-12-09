using System.Collections.ObjectModel;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using PsApp;
using PsRules;

AppBuilder.Configure<App>()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions())
    .SetupWithoutStarting();

var home = Path.Combine(Path.GetTempPath(), "ps-ui-test", Guid.NewGuid().ToString("N"));
Environment.SetEnvironmentVariable("POE2SMOOTHER_HOME", home);

var packPath = Path.Combine(home, "rulepacks", "default.json");
RulePackStore.Save(new RulePack
{
    Name = "UI Test",
    Categories =
    [
        new RuleCategory
        {
            Id = "skill.fire",
            Group = "skills",
            Label = new() { ["zh"] = "火焰", ["en"] = "Fire" },
            Rules =
            [
                new Rule
                {
                    Path = "metadata/effects/spells/fire/fireball.ao",
                    Strategy = StrategyKind.StripAttachments
                }
            ]
        },
        new RuleCategory
        {
            Id = "league.delirium",
            Group = "leagues",
            Label = new() { ["zh"] = "迷雾", ["en"] = "Delirium" },
            Rules =
            [
                new Rule
                {
                    Path = "metadata/effects/environment/league_delirium/fog.ao",
                    Strategy = StrategyKind.StripAttachments
                }
            ]
        },
        new RuleCategory
        {
            Id = "mtx.spells",
            Group = "mtx",
            Label = new() { ["zh"] = "外观", ["en"] = "MTX" },
            Rules =
            [
                new Rule
                {
                    Path = "metadata/effects/microtransactions/spells/mtx.ao",
                    Strategy = StrategyKind.StripAttachments
                }
            ]
        },
        new RuleCategory
        {
            Id = "mtx.rings",
            Group = "mtx",
            Label = new() { ["zh"] = "戒指", ["en"] = "Rings" },
            Rules =
            [
                new Rule
                {
                    Path = "metadata/effects/microtransactions/rings/ring.ao",
                    Strategy = StrategyKind.StripAttachments
                }
            ]
        }
    ],
    Presets = new()
    {
        ["safe"] = ["skill.*", "mtx.*"],
        ["clean"] = ["skill.*", "mtx.*", "league.*"],
        ["performance"] = ["league.*"],
        ["full"] = ["*"]
    }
}, packPath);

// The drop-downs hold items (bilingual labels), not bare tokens: select by id the way the app does.
static object ItemById(object source, string id) =>
    ((System.Collections.IEnumerable)source).Cast<object>()
        .First(i => (i.GetType().Name == "PresetItem" ? ((dynamic)i).Id
                     : i.GetType().Name == "LanguageItem" ? ((dynamic)i).Id
                     : (string)i) == id);

var window = new MainWindow();
var gamePath = window.FindControl<TextBox>("GamePathBox");
var categoryGroupList = window.FindControl<ItemsControl>("CategoryGroupList");
var searchBox = window.FindControl<TextBox>("CategorySearchBox");
var groupFilter = window.FindControl<ComboBox>("GroupFilterBox");
var emptyText = window.FindControl<TextBlock>("FilterEmptyText");
var ignoreBox = window.FindControl<TextBox>("IgnoreBox");

if (window.Title != "PoE2 Smoother") throw new Exception("unexpected title");
if (gamePath == null) throw new Exception("GamePathBox missing");
if (categoryGroupList == null) throw new Exception("CategoryGroupList missing");
if (searchBox == null) throw new Exception("CategorySearchBox missing");
if (groupFilter == null) throw new Exception("GroupFilterBox missing");
if (emptyText == null) throw new Exception("FilterEmptyText missing");
if (ignoreBox == null) throw new Exception("IgnoreBox missing");

var loadPack = typeof(MainWindow).GetMethod("LoadPack",
    BindingFlags.Instance | BindingFlags.NonPublic)
    ?? throw new Exception("LoadPack not found");
loadPack.Invoke(window, [packPath]);
Dispatcher.UIThread.RunJobs();

var groups = (ObservableCollection<CategoryGroupRow>)categoryGroupList.ItemsSource!;
if (groups.Count != 3) throw new Exception($"expected 3 groups, got {groups.Count}");

var skillsGroup = groups.Single(g => g.Group == "skills");
var leaguesGroup = groups.Single(g => g.Group == "leagues");
if (skillsGroup.IsSelected != true)
    throw new Exception("safe preset should select the skills group");
if (leaguesGroup.IsSelected != false)
    throw new Exception("safe preset should leave the leagues group unselected");

leaguesGroup.SetSelection(true);
if (leaguesGroup.IsSelected != true || leaguesGroup.Categories.Any(c => !c.IsSelected))
    throw new Exception("select whole group failed");

leaguesGroup.SetSelection(false);
if (leaguesGroup.IsSelected != false || leaguesGroup.Categories.Any(c => c.IsSelected))
    throw new Exception("clear whole group failed");

// ---------------------------------------------------------------------------
// Rows are bilingual; 语言 decides which side leads
// ---------------------------------------------------------------------------
var languageBox = window.FindControl<ComboBox>("LanguageBox") ?? throw new Exception("LanguageBox missing");
var fireZh = skillsGroup.Categories.Single(c => c.Id == "skill.fire");
if (fireZh.Label != "火焰" || fireZh.LabelSecondary != "Fire" || fireZh.CountText != "1 个文件")
    throw new Exception($"zh row should read 火焰 / Fire with a Chinese count: {fireZh.Label} | {fireZh.LabelSecondary} | {fireZh.CountText}");

// The shipped table overrides what the pack stored, which is how old rule packs get current
// wording without a GGPK re-scan.
var mtxZh = groups.Single(g => g.Group == "mtx").Categories.Single(c => c.Id == "mtx.spells");
if (mtxZh.Label != "法術外觀" || mtxZh.LabelSecondary != "MTX")
    throw new Exception($"label table should win over the pack's own zh: {mtxZh.Label} | {mtxZh.LabelSecondary}");

languageBox.SelectedItem = ItemById(languageBox.ItemsSource, "en");
Dispatcher.UIThread.RunJobs();
var fireEn = groups.Single(g => g.Group == "skills").Categories.Single(c => c.Id == "skill.fire");
if (fireEn.Label != "Fire" || fireEn.LabelSecondary != "火焰" || fireEn.CountText != "1 files")
    throw new Exception($"en should lead with the English name: {fireEn.Label} | {fireEn.LabelSecondary} | {fireEn.CountText}");
languageBox.SelectedItem = ItemById(languageBox.ItemsSource, "zh");
Dispatcher.UIThread.RunJobs();

// The search box matches both languages whichever one is primary.
// The pack says 迷雾 (simplified, written in 2026-11) while the shipped table renders 迷霧 — both must find the row.
searchBox.Text = "迷雾";
Dispatcher.UIThread.RunJobs();
if (groups.Count != 1 || groups[0].Group != "leagues")
    throw new Exception($"searching in Chinese failed: {groups.Count} groups");
searchBox.Text = "Delirium";
Dispatcher.UIThread.RunJobs();
if (groups.Count != 1 || groups[0].Group != "leagues")
    throw new Exception($"searching in English while zh is selected failed: {groups.Count} groups");
searchBox.Text = "";
Dispatcher.UIThread.RunJobs();

searchBox.Text = "fire";
Dispatcher.UIThread.RunJobs();
if (groups.Count != 1 || groups[0].Group != "skills")
    throw new Exception($"search by name failed: {groups.Count}");

searchBox.Text = "fireball";
Dispatcher.UIThread.RunJobs();
if (groups.Count != 1 || groups[0].Categories.Single().Id != "skill.fire")
    throw new Exception("search by path failed");

searchBox.Text = "";
groupFilter.SelectedIndex = 1; // skills
Dispatcher.UIThread.RunJobs();
if (groups.Count != 1 || groups[0].Group != "skills" || groups[0].Categories.Count != 1)
    throw new Exception($"group filter failed: {groups.Count}");

searchBox.Text = "zzz-no-match";
Dispatcher.UIThread.RunJobs();
if (groups.Count != 0 || !emptyText.IsVisible)
    throw new Exception("empty state failed");

// ---------------------------------------------------------------------------
// Preset seeding, tri-state partial, and zero-match / unknown-preset warnings
// ---------------------------------------------------------------------------
searchBox.Text = "";
groupFilter.SelectedIndex = 0;
Dispatcher.UIThread.RunJobs();

var presetBox = window.FindControl<ComboBox>("PresetBox") ?? throw new Exception("PresetBox missing");
var statusText = window.FindControl<TextBlock>("StatusText") ?? throw new Exception("StatusText missing");
var selectionText = window.FindControl<TextBlock>("SelectionText") ?? throw new Exception("SelectionText missing");
var applyButton = window.FindControl<Button>("ApplyButton") ?? throw new Exception("ApplyButton missing");
var refreshStatus = typeof(MainWindow).GetMethod("RefreshStatus",
    BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("RefreshStatus not found");

// fake game so RefreshStatus passes its no-game early-return and re-evaluates the Apply gate
var gameField = typeof(MainWindow).GetField("_game", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new Exception("_game field not found");
gameField.SetValue(window, new PsCore.GameLocation(
    Path.Combine(home, "fakegame"),
    Path.Combine(home, "fakegame", "Bundles2"),
    Path.Combine(home, "fakegame", "Bundles2", "_.index.bin")));

// partial manual change flips a multi-category group checkbox to three-state
var mtxRow = groups.Single(g => g.Group == "mtx");
if (mtxRow.Categories.Count != 2 || mtxRow.IsSelected != true)
    throw new Exception($"mtx group should have 2 checked categories: {mtxRow.Categories.Count}");
mtxRow.Categories[0].IsSelected = false;
Dispatcher.UIThread.RunJobs();
if (mtxRow.IsSelected != null)
    throw new Exception("group checkbox should be partial (null) after unchecking one category");
mtxRow.Categories[0].IsSelected = true;
Dispatcher.UIThread.RunJobs();
if (mtxRow.IsSelected != true)
    throw new Exception("group checkbox should recover to checked");

// switching preset re-seeds every group
presetBox.SelectedItem = ItemById(presetBox.ItemsSource, "performance");
Dispatcher.UIThread.RunJobs();
groups = (ObservableCollection<CategoryGroupRow>)categoryGroupList.ItemsSource!;
if (groups.Single(g => g.Group == "leagues").IsSelected != true ||
    groups.Single(g => g.Group == "skills").IsSelected != false)
    throw new Exception("performance preset should re-seed selections (leagues on, skills off)");

// pack whose ids match no preset selector: unknown preset name must warn, not fail silently
var foreignAll = Path.Combine(home, "rulepacks", "foreign-all.json");
RulePackStore.Save(new RulePack
{
    Name = "Foreign All",
    Categories =
    [
        new RuleCategory
        {
            Id = "fx.spells.fire",
            Group = "misc",
            Label = new() { ["en"] = "Fx" },
            Rules = [new Rule { Path = "fx/fireball.ao", Strategy = StrategyKind.StripAttachments }]
        },
        // what the builder wrote before it framed the zh slot: English in both places
        new RuleCategory
        {
            Id = "skill.zzz_stale",
            Group = "skills",
            Label = new() { ["zh"] = "Old Name", ["en"] = "Old Name" },
            Rules = [new Rule { Path = "metadata/effects/spells/zzz/a.ao", Strategy = StrategyKind.StripAttachments }]
        }
    ],
    Presets = new() { ["full"] = ["*"] }
}, foreignAll);
loadPack.Invoke(window, [foreignAll]);
refreshStatus.Invoke(window, null);
Dispatcher.UIThread.RunJobs();
if (!statusText.Text!.Contains("不在规则包") || !statusText.Text.Contains("not found"))
    throw new Exception($"unknown preset name should warn: {statusText.Text}");
if (!selectionText.Text!.Contains("已选 2/2"))
    throw new Exception($"unknown preset should fall back to all-selected: {selectionText.Text}");
if (!applyButton.IsEnabled)
    throw new Exception("apply should stay enabled while rows are selected");

// A pack with no zh at all must show the name once, not "Fx / Fx".
var foreignRow = groups.SelectMany(g => g.Categories).Single(c => c.Id == "fx.spells.fire");
if (foreignRow.Label != "Fx" || foreignRow.LabelSecondary != null || foreignRow.FullLabel != "Fx")
    throw new Exception($"english-only pack should not repeat itself: {foreignRow.FullLabel}");

// The row a 2026-11 pack really has: English in the zh slot. It must arrive framed, not bare —
// that is the whole reason framing lives in LabelFor instead of only in the builder.
var staleRow = groups.SelectMany(g => g.Categories).Single(c => c.Id == "skill.zzz_stale");
if (staleRow.Label != "技能: Old Name" || staleRow.LabelSecondary != null)
    throw new Exception($"stale pack row should be framed without repeating: {staleRow.FullLabel}");

// known preset that matches zero categories: amber warning + Apply disabled + honest count
var foreignSafe = Path.Combine(home, "rulepacks", "foreign-safe.json");
RulePackStore.Save(new RulePack
{
    Name = "Foreign Safe",
    Categories =
    [
        new RuleCategory
        {
            Id = "fx.spells.fire",
            Group = "misc",
            Label = new() { ["en"] = "Fx" },
            Rules = [new Rule { Path = "fx/fireball.ao", Strategy = StrategyKind.StripAttachments }]
        }
    ],
    Presets = new() { ["safe"] = ["skill.*", "mtx.*"], ["full"] = ["*"] }
}, foreignSafe);
presetBox.SelectedItem = ItemById(presetBox.ItemsSource, "safe");
Dispatcher.UIThread.RunJobs();
loadPack.Invoke(window, [foreignSafe]);
refreshStatus.Invoke(window, null);
Dispatcher.UIThread.RunJobs();
if (!statusText.Text!.Contains("未匹配任何类别") && !statusText.Text.Contains("matched 0"))
    throw new Exception($"zero-match preset should warn: {statusText.Text}");
if (!selectionText.Text!.Contains("已选 0/1"))
    throw new Exception($"selection text should show 0/1: {selectionText.Text}");
if (applyButton.IsEnabled)
    throw new Exception("apply must be disabled when the preset matches nothing");

// original pack still loads cleanly afterwards
loadPack.Invoke(window, [packPath]);
refreshStatus.Invoke(window, null);
Dispatcher.UIThread.RunJobs();
if (!selectionText.Text!.Contains("已选 3/4"))
    throw new Exception($"safe should re-select 3 of 4: {selectionText.Text}");

// ---------------------------------------------------------------------------
// Sponsor tab: sits last, right after Settings, and its embedded QR resolves
// ---------------------------------------------------------------------------
var tabControl = window.GetLogicalDescendants().OfType<TabControl>().Single();
var tabs = tabControl.Items.OfType<TabItem>().ToList();
if (tabs.Count != 6)
    throw new Exception($"expected 6 tabs, got {tabs.Count}");
if (tabs[^1].Header is not string sponsorHeader || !sponsorHeader.Contains("赞助"))
    throw new Exception($"last tab should be the sponsor tab: {tabs[^1].Header}");
if (tabs[^2].Header is not string settingsHeader || !settingsHeader.Contains("设置"))
    throw new Exception($"sponsor tab must follow settings: {tabs[^2].Header}");

tabControl.SelectedItem = tabs[^1];
Dispatcher.UIThread.RunJobs();

// A bad avares:// URI throws while the window's XAML loads, so reaching here with
// a set Source means Assets/sponsor-alipay.jpg is embedded (AvaloniaResource item).
// The headless platform decodes every bitmap as 1x1, so pixel size is not assertable.
var images = window.GetLogicalDescendants().OfType<Image>().ToList();
if (images.Count != 1)
    throw new Exception($"expected exactly one image (the sponsor QR), got {images.Count}");
if (images[0].Source == null)
    throw new Exception("sponsor QR did not load from avares://");

// ---------------------------------------------------------------------------
// Windows / standalone support: browse button, elevate button, target kind line
// ---------------------------------------------------------------------------
var browseButton = window.FindControl<Button>("BrowseButton") ?? throw new Exception("BrowseButton missing");
var elevateButton = window.FindControl<Button>("ElevateButton") ?? throw new Exception("ElevateButton missing");
var kindText = window.FindControl<TextBlock>("KindText") ?? throw new Exception("KindText missing");
if (elevateButton.IsVisible)
    throw new Exception("elevate button must stay hidden until a write is denied");
if (browseButton.Content?.ToString()?.Contains("Browse") != true)
    throw new Exception($"browse button label: {browseButton.Content}");

var updateKind = typeof(MainWindow).GetMethod("UpdateKindText",
    BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("UpdateKindText not found");

gameField.SetValue(window, new PsCore.GameLocation(
    Path.Combine(home, "standalone"),
    "",
    "",
    null,
    PsCore.GameLocationKind.StandaloneGgpk,
    Path.Combine(home, "standalone", "Content.ggpk")));
updateKind.Invoke(window, null);
Dispatcher.UIThread.RunJobs();
if (kindText.Text?.Contains("实验性") != true || kindText.Text?.Contains("Content.ggpk") != true)
    throw new Exception($"standalone kind hint missing: {kindText.Text}");

gameField.SetValue(window, new PsCore.GameLocation(
    Path.Combine(home, "fakegame"),
    Path.Combine(home, "fakegame", "Bundles2"),
    Path.Combine(home, "fakegame", "Bundles2", "_.index.bin")));
updateKind.Invoke(window, null);
Dispatcher.UIThread.RunJobs();
if (kindText.Text?.Contains("Steam") != true)
    throw new Exception($"steam kind hint missing: {kindText.Text}");

// ---------------------------------------------------------------------------
// 勾选实验性 → apply → restore: the whole loop through the real checkbox and buttons
// ---------------------------------------------------------------------------
{
    // A real, writable synthetic client: one stable .ao rule plus the two blanking strategies
    // (.pet/.mat) that the experimental checkbox gates.
    var loopRoot = PsTests.TestIndexBuilder.NewRoot("ui-experimental");
    const string loopAoPath = "metadata/effects/spells/fire/fireball.ao";
    const string loopPetPath = "metadata/effects/spells/fire/burn.pet";
    const string loopMatPath = "metadata/effects/spells/fire/shield.mat";
    var loopOriginalAo = "version 1\nAddAttached( 'metadata/effects/spells/fire/burn.pet', <root> );\nKeepThis();\n";
    // Both originals are deliberately bigger than any blank template, so "the template was written"
    // can never be satisfied by a file that was never touched.
    var loopPetBytes = PsTests.BlankAssert.Fixture(loopPetPath);
    var loopMatBytes = PsTests.BlankAssert.Fixture(loopMatPath);
    var loopBundles = Path.Combine(loopRoot, "Bundles2");
    var loopIndex = PsTests.TestIndexBuilder.Build(loopBundles, new (string, byte[])[]
    {
        (loopAoPath, Encoding.UTF8.GetBytes(loopOriginalAo)),
        (loopPetPath, loopPetBytes),
        (loopMatPath, loopMatBytes)
    });
    var loopPackPath = Path.Combine(home, "rulepacks", "ui-experimental.json");
    var (loopPack, loopPackStats) = RulePackBuilder.Build(
        [loopAoPath, loopPetPath, loopMatPath], "UI Experimental", "test");
    if (loopPackStats.Rules != 3 || loopPack.Categories.Sum(c => c.Rules.Count(r => r.Experimental)) != 2)
        throw new Exception($"fixture should carry 3 rules / 2 experimental: {loopPackStats.Rules}");
    RulePackStore.Save(loopPack, loopPackPath);

    var loopGame = PsCore.SteamLibraryLocator.FromIndex(loopIndex);
    var loopWindow = new MainWindow();
    var loopTier = loopWindow.FindControl<ComboBox>("TierBox")
                   ?? throw new Exception("TierBox missing");
    // Selecting through the real combo box runs OnTierChanged, so this is what a user does —
    // not just poking a field. Labels come from TierItem.For, the same source the window builds.
    void SetTier(RiskTier tier)
    {
        loopTier.SelectedItem = TierItem.For(tier);
        Dispatcher.UIThread.RunJobs();
    }
    RiskTier CurrentTier() => (loopTier.SelectedItem as TierItem)?.Tier ?? RiskTier.Safe;
    var loopApply = loopWindow.FindControl<Button>("ApplyButton") ?? throw new Exception("ApplyButton missing");
    var loopRestore = loopWindow.FindControl<Button>("RestoreButton") ?? throw new Exception("RestoreButton missing");
    var loopStatus = loopWindow.FindControl<TextBlock>("StatusText") ?? throw new Exception("StatusText missing");
    var loopState = loopWindow.FindControl<TextBlock>("StateText") ?? throw new Exception("StateText missing");
    var loopLog = loopWindow.FindControl<TextBox>("LogBox") ?? throw new Exception("LogBox missing");
    var loopStateFile = Path.Combine(home, "state.json");

    gameField.SetValue(loopWindow, loopGame);
    loadPack.Invoke(loopWindow, [loopPackPath]);
    refreshStatus.Invoke(loopWindow, null);
    Dispatcher.UIThread.RunJobs();

    if (CurrentTier() != RiskTier.Safe)
        throw new Exception($"a fresh window must start on the safe tier, got {CurrentTier()}");
    if (File.Exists(loopStateFile))
        throw new Exception("the loop needs a clean state file to start from");

    // Apply/Restore are async void handlers: the click arms the button, the second click runs
    // the work on a background task and reports through StatusText. Pump the dispatcher until
    // a terminal message lands, then assert against the bytes actually written to the index.
    void ClickTwice(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    void PumpUntil(Func<bool> settled, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (!settled())
        {
            if (DateTime.UtcNow > deadline)
                throw new Exception($"GUI {what} timed out at: {loopStatus.Text}");
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(20);
        }
        Dispatcher.UIThread.RunJobs();
    }

    bool ApplySettled() => loopStatus.Text is { } t &&
                           (t.Contains("应用完成") || t.Contains("没有生效") || t.Contains("应用失败") ||
                            t.Contains("已是最新"));
    bool RestoreSettled() => loopStatus.Text is { } t &&
                             (t.Contains("还原完成") || t.Contains("还原失败"));

    byte[] LiveBytes(string path)
    {
        using var read = PsCore.IndexSession.OpenReadOnly(loopGame);
        read.TryGetFile(path, out var record);
        return record!.Read().ToArray();
    }

    // Safe tier: only the .ao is suppressed, and both blanking rules have to be reported —
    // split by tier, so a 50k .mat class can't hide inside one "experimental" number.
    ClickTwice(loopApply);
    PumpUntil(ApplySettled, "safe apply");
    if (loopStatus.Text!.Contains("应用完成") != true)
        throw new Exception($"safe apply failed: {loopStatus.Text}");
    if (!loopStatus.Text.Contains("1/3 active") ||
        !loopStatus.Text.Contains("实验 2 / experimental") ||
        !loopStatus.Text.Contains("特效 1") || !loopStatus.Text.Contains("材质 1"))
        throw new Exception($"skip buckets not reported per tier while on safe: {loopStatus.Text}");
    if (loopLog.Text!.Contains("skipped at tier") != true)
        throw new Exception($"loading a pack with blanking rules should hint at the tier box: {loopLog.Text}");
    if (LiveBytes(loopPetPath).SequenceEqual(loopPetBytes) != true)
        throw new Exception(".pet must stay untouched on the safe tier");
    if (LiveBytes(loopMatPath).SequenceEqual(loopMatBytes) != true)
        throw new Exception(".mat must stay untouched on the safe tier");

    // fx tier: the particle file blanks, the material still does not. This split is the whole
    // point of the tier box; the old checkbox could not express it at all.
    SetTier(RiskTier.Fx);
    ClickTwice(loopApply);
    PumpUntil(ApplySettled, "fx apply");
    if (loopStatus.Text!.Contains("应用完成") != true)
        throw new Exception($"fx apply failed: {loopStatus.Text}");
    if (!PsTests.BlankAssert.IsTemplated(loopPetPath, LiveBytes(loopPetPath)))
        throw new Exception("fx tier must blank the .pet with its template");
    if (LiveBytes(loopMatPath).SequenceEqual(loopMatBytes) != true)
        throw new Exception("fx tier must leave the .mat alone");
    if (!loopStatus.Text.Contains("材质 1"))
        throw new Exception($"fx apply should still report the one material rule it skipped: {loopStatus.Text}");

    ClickTwice(loopRestore);
    PumpUntil(RestoreSettled, "fx restore");

    // Material tier: one click opens the in-window confirmation instead of writing, and only
    // the explicit confirm button performs the write (it replaces the four-second arm).
    SetTier(RiskTier.Material);
    loopApply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    var loopConfirmPanel = loopWindow.FindControl<Border>("MaterialConfirmPanel")
                           ?? throw new Exception("MaterialConfirmPanel missing");
    var loopConfirm = loopWindow.FindControl<Button>("MaterialConfirmButton")
                      ?? throw new Exception("MaterialConfirmButton missing");
    var loopConfirmText = loopWindow.FindControl<TextBlock>("MaterialConfirmText")
                          ?? throw new Exception("MaterialConfirmText missing");
    PumpUntil(() => loopConfirmPanel.IsVisible == true, "material confirmation panel");
    if (loopConfirmText.Text!.Contains("1 个 .mat") != true)
        throw new Exception($"the panel must name what it is about to destroy: {loopConfirmText.Text}");

    loopConfirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    PumpUntil(ApplySettled, "material apply");
    if (loopStatus.Text!.Contains("应用完成") != true)
        throw new Exception($"material apply failed: {loopStatus.Text}");
    if (!loopStatus.Text.Contains("3/3 active") || !loopStatus.Text.Contains("实验 0 / experimental"))
        throw new Exception($"the material tier should move both skipped rules into the change set: {loopStatus.Text}");
    if (!PsTests.BlankAssert.IsTemplated(loopPetPath, LiveBytes(loopPetPath)))
        throw new Exception("material apply must blank the .pet");
    if (!PsTests.BlankAssert.IsTemplated(loopMatPath, LiveBytes(loopMatPath)))
        throw new Exception("material apply must blank the .mat");
    if (Encoding.UTF8.GetString(LiveBytes(loopAoPath)).Contains("AddAttached"))
        throw new Exception("material apply must keep suppressing the .ao");
    if (!File.Exists(loopStateFile))
        throw new Exception("apply must leave a state file behind");

    // Same settings again, straight through the GUI: the first click previews (live patch makes
    // everything Unchanged → no confirmation panel to re-raise), the second runs the fast path.
    // The old behaviour here was a silent full rollback + rewrite and "3/3 active" a second time.
    loopApply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    if (loopConfirmPanel.IsVisible == true)
        throw new Exception("a byte-identical re-apply must not re-show the material confirmation");
    loopApply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    PumpUntil(ApplySettled, "identical re-apply");
    if (loopStatus.Text!.Contains("已是最新") != true)
        throw new Exception($"second identical apply must report already-up-to-date: {loopStatus.Text}");
    if (LiveBytes(loopMatPath).SequenceEqual(loopMatBytes))
        throw new Exception("identical re-apply must not have rolled the blanked .mat back");
    if (!PsTests.BlankAssert.IsTemplated(loopPetPath, LiveBytes(loopPetPath)))
        throw new Exception("identical re-apply must keep the blanked .pet patched");
    if (!File.Exists(loopStateFile))
        throw new Exception("identical re-apply must not clear the applied state");

    // The flagship scenario, through the UI: the materials were the mistake, the rest is wanted.
    // A scoped restore must give the .mat files back and leave the script surgery and the blanked
    // particle file exactly where they were — the old build could only undo all of it or none.
    var loopScopeBox = loopWindow.FindControl<ComboBox>("RestoreScopeBox")
                       ?? throw new Exception("RestoreScopeBox missing");
    var materialOnly = loopScopeBox.Items.OfType<RestoreScopeItem>()
        .First(item => item.Tiers is { Count: 1 } only && only.Contains(RiskTier.Material));
    loopScopeBox.SelectedItem = materialOnly;
    Dispatcher.UIThread.RunJobs();

    ClickTwice(loopRestore);
    PumpUntil(RestoreSettled, "scoped restore");
    if (loopStatus.Text!.Contains("还原完成") != true)
        throw new Exception($"scoped restore failed: {loopStatus.Text}");
    if (LiveBytes(loopMatPath).SequenceEqual(loopMatBytes) != true)
        throw new Exception("a material-scoped restore must give the .mat bytes back");
    if (!PsTests.BlankAssert.IsTemplated(loopPetPath, LiveBytes(loopPetPath)))
        throw new Exception("a material-scoped restore must leave the blanked .pet alone");
    if (Encoding.UTF8.GetString(LiveBytes(loopAoPath)).Contains("AddAttached"))
        throw new Exception("a material-scoped restore must leave the .ao surgery in place");
    if (!File.Exists(loopStateFile))
        throw new Exception("the kept suppressions must still be tracked after a scoped restore");
    if (loopState.Text!.Contains("原始 / original") == true)
        throw new Exception($"status must not claim an original client after a partial restore: {loopState.Text}");

    // Back to restoring everything: the remainder has to go back too, and the state file with it.
    loopScopeBox.SelectedItem = loopScopeBox.Items.OfType<RestoreScopeItem>().First(item => item.Tiers == null);
    Dispatcher.UIThread.RunJobs();
    ClickTwice(loopRestore);
    PumpUntil(RestoreSettled, "restore");
    if (loopStatus.Text!.Contains("还原完成") != true)
        throw new Exception($"restore failed: {loopStatus.Text}");
    if (File.Exists(loopStateFile))
        throw new Exception("restore must clear the state file");
    if (LiveBytes(loopPetPath).SequenceEqual(loopPetBytes) != true)
        throw new Exception("restored .pet must have its original bytes");
    if (LiveBytes(loopMatPath).SequenceEqual(loopMatBytes) != true)
        throw new Exception("restored .mat must have its original bytes");
    if (Encoding.UTF8.GetString(LiveBytes(loopAoPath)) != loopOriginalAo)
        throw new Exception("restored .ao must have its original script");
    if (loopState.Text!.Contains("原始 / original") != true)
        throw new Exception($"status should read original after restore: {loopState.Text}");

    // The tier is a preference: it has to survive a restart, serialized as a string (these option
    // objects have no JsonStringEnumConverter, so an enum property would land as an integer),
    // and the legacy boolean must stay mirrored for older builds.
    var saveSettings = typeof(MainWindow).GetMethod("SaveSettings",
        BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("SaveSettings not found");
    saveSettings.Invoke(loopWindow, null);
    var savedSettings = File.ReadAllText(Path.Combine(home, "settings.json"));
    if (!savedSettings.Contains("\"ExperimentalTier\": \"material\""))
        throw new Exception($"the tier must be persisted as a string: {savedSettings}");
    if (!savedSettings.Contains("\"IncludeExperimental\": true"))
        throw new Exception($"the legacy boolean must be mirrored: {savedSettings}");
    var reopened = new MainWindow();
    var reopenedTier = reopened.FindControl<ComboBox>("TierBox")
                       ?? throw new Exception("TierBox missing on a reopened window");
    if ((reopenedTier.SelectedItem as TierItem)?.Tier != RiskTier.Material)
        throw new Exception("a reopened window must restore the material tier");
    if (File.ReadAllText(Path.Combine(home, "settings.json")) != savedSettings)
        throw new Exception("opening a window must not rewrite the saved settings");

    // A profile carries the tier too: 存档案 → 降档 → 载入档案 must put it back.
    var loopProfileName = loopWindow.FindControl<TextBox>("ProfileNameBox")
                          ?? throw new Exception("ProfileNameBox missing");
    var saveProfile = typeof(MainWindow).GetMethod("OnSaveProfile",
        BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("OnSaveProfile not found");
    var loadProfile = typeof(MainWindow).GetMethod("OnLoadProfile",
        BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("OnLoadProfile not found");

    SetTier(RiskTier.Material);
    loopProfileName.Text = "ui-experimental";
    saveProfile.Invoke(loopWindow, new object?[] { null, null });
    SetTier(RiskTier.Safe);
    loadProfile.Invoke(loopWindow, new object?[] { null, null });
    Dispatcher.UIThread.RunJobs();
    if (CurrentTier() != RiskTier.Material)
        throw new Exception("loading a profile must restore its saved tier");

    // …and dropping the tier back has to persist too — a reopened window must not stay on material.
    SetTier(RiskTier.Safe);
    saveSettings.Invoke(loopWindow, null);
    if ((new MainWindow()).FindControl<ComboBox>("TierBox") is { SelectedItem: TierItem reopenedSafe } &&
        reopenedSafe.Tier != RiskTier.Safe)
        throw new Exception("a reopened window must restore the safe tier");

    // Leaving the tier on safe after the loop means a later apply still never touches those files.
    ClickTwice(loopApply);
    PumpUntil(ApplySettled, "re-apply after restore");
    if (loopStatus.Text!.Contains("1/3 active") != true)
        throw new Exception($"re-applying unticked should skip both blanking rules again: {loopStatus.Text}");
    if (LiveBytes(loopPetPath).SequenceEqual(loopPetBytes) != true)
        throw new Exception("re-applied unticked run must leave the .pet alone");
    ClickTwice(loopRestore);
    PumpUntil(RestoreSettled, "final restore");
    if (LiveBytes(loopAoPath).SequenceEqual(Encoding.UTF8.GetBytes(loopOriginalAo)) != true)
        throw new Exception("the loop must end on the original client bytes");

    // The "write strategy" box is the escape hatch back to the old 0-byte behaviour. A fresh window
    // must start on templates, and the choice has to survive both a save and a restart.
    var loopStyleBox = loopWindow.FindControl<ComboBox>("BlankStyleBox")
                       ?? throw new Exception("BlankStyleBox missing");
    WriteStrategyItem PickStrategy(WriteStrategy want) =>
        loopStyleBox.Items.OfType<WriteStrategyItem>().First(i => i.Strategy == want);
    if (loopStyleBox.Items.OfType<WriteStrategyItem>().Count() != 5)
        throw new Exception("the write-strategy box must offer all five strategies");
    if ((loopStyleBox.SelectedItem as WriteStrategyItem)?.Strategy != WriteStrategy.Template)
        throw new Exception("a window must default to writing valid empty templates");
    if ((new MainWindow()).FindControl<ComboBox>("BlankStyleBox") is not { SelectedItem: WriteStrategyItem fresh }
        || fresh.Strategy != WriteStrategy.Template)
        throw new Exception("a reopened window must default to the template style too");
    // The compression toggles only appear for a compression-containing strategy.
    if (loopWindow.FindControl<Border>("CompressionPanel")!.IsVisible)
        throw new Exception("compression panel must be hidden for the template strategy");

    loopStyleBox.SelectedItem = PickStrategy(WriteStrategy.Empty);
    Dispatcher.UIThread.RunJobs();
    SetTier(RiskTier.Material);
    loopApply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    PumpUntil(() => loopWindow.FindControl<Border>("MaterialConfirmPanel")!.IsVisible == true, "material panel (empty style)");
    loopWindow.FindControl<Button>("MaterialConfirmButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    PumpUntil(ApplySettled, "empty-style apply");
    if (LiveBytes(loopPetPath).Length != 0)
        throw new Exception("--blank-style empty must still write a 0-byte file");
    saveSettings.Invoke(loopWindow, null);
    var styleSettings = File.ReadAllText(Path.Combine(home, "settings.json"));
    if (!styleSettings.Contains("\"BlankStyle\": \"empty\"") || !styleSettings.Contains("\"WriteStrategy\": \"empty\""))
        throw new Exception($"the write strategy and its legacy mirror must persist: {styleSettings}");
    if ((new MainWindow()).FindControl<ComboBox>("BlankStyleBox") is not { SelectedItem: WriteStrategyItem reopenedStyle }
        || reopenedStyle.Strategy != WriteStrategy.Empty)
        throw new Exception("a reopened window must restore the empty-byte style");

    // A compression-containing strategy reveals the compression panel; a blanking one hides it.
    loopStyleBox.SelectedItem = PickStrategy(WriteStrategy.CompressThenTemplate);
    Dispatcher.UIThread.RunJobs();
    if (!loopWindow.FindControl<Border>("CompressionPanel")!.IsVisible)
        throw new Exception("compression panel must appear for a compress-then strategy");
    loopStyleBox.SelectedItem = PickStrategy(WriteStrategy.CompressionOnly);
    Dispatcher.UIThread.RunJobs();
    if (!loopWindow.FindControl<Border>("CompressionPanel")!.IsVisible)
        throw new Exception("compression panel must appear for compress-only");

    // Back to templates and everything clean again, so the loop still ends on original bytes.
    loopStyleBox.SelectedItem = PickStrategy(WriteStrategy.Template);
    if (loopWindow.FindControl<Border>("CompressionPanel")!.IsVisible)
        throw new Exception("compression panel must hide again for the template strategy");
    Dispatcher.UIThread.RunJobs();
    ClickTwice(loopRestore);
    PumpUntil(RestoreSettled, "restore after empty style");
    SetTier(RiskTier.Safe);
    if (LiveBytes(loopPetPath).SequenceEqual(loopPetBytes) != true)
        throw new Exception("the loop must still end on the original .pet bytes");
    if (LiveBytes(loopAoPath).SequenceEqual(Encoding.UTF8.GetBytes(loopOriginalAo)) != true)
        throw new Exception("the loop must end on the original client bytes");
}

// ---------------------------------------------------------------------------
// 压缩框档位解锁:勾得上 = 生效得了;降档自动解勾并说明原因
// ---------------------------------------------------------------------------
{
    var gateWindow = new MainWindow();
    var gateTier = gateWindow.FindControl<ComboBox>("TierBox") ?? throw new Exception("TierBox missing");
    CheckBox GateBox(string name) => gateWindow.FindControl<CheckBox>(name)
                                     ?? throw new Exception($"{name} missing");
    void GTier(RiskTier t)
    {
        gateTier.SelectedItem = TierItem.For(t);
        Dispatcher.UIThread.RunJobs();
    }
    bool All(params string[] names) => names.All(n => GateBox(n).IsEnabled);
    bool None(params string[] names) => names.All(n => !GateBox(n).IsEnabled);
    string[] TexBoxes = ["CompressTexCheck", "TexDownscaleCheck"];
    string[] FxBoxes = ["CompressShaderCheck", "MeshLodCheck", "MeshDecimateCheck"];

    // The "367 active" trap: boxes must not be tickable where the tier would silently ignore them.
    GTier(RiskTier.Safe);
    if (!None(TexBoxes) || !None(FxBoxes))
        throw new Exception("no compression box may be enabled below the fx tier");
    GTier(RiskTier.Fx);
    if (!All(FxBoxes) || !None(TexBoxes))
        throw new Exception("fx must unlock shader/mesh but keep textures locked (material tier)");
    GTier(RiskTier.Material);
    if (!All(FxBoxes) || !GateBox("CompressTexCheck").IsEnabled)
        throw new Exception("material unlocks every compression box");
    if (GateBox("TexDownscaleCheck").IsEnabled)
        throw new Exception("downscale waits for its master box even at material tier");
    GateBox("CompressTexCheck").IsChecked = true;
    Dispatcher.UIThread.RunJobs();
    if (!GateBox("TexDownscaleCheck").IsEnabled)
        throw new Exception("checking 同分辨率 must enable 降分辨率 at material tier");
    foreach (var name in FxBoxes.Concat(TexBoxes))
        GateBox(name).IsChecked = true;
    Dispatcher.UIThread.RunJobs();

    // Lowering the tier unticks what it can no longer honor, with a logged reason.
    GTier(RiskTier.Fx);
    if (GateBox("CompressTexCheck").IsChecked == true || GateBox("TexDownscaleCheck").IsChecked == true)
        throw new Exception("dropping to fx must untick both texture boxes");
    if (GateBox("CompressShaderCheck").IsChecked != true)
        throw new Exception("dropping to fx must leave fx-tier ticks alone");
    var gateLog = gateWindow.FindControl<TextBox>("LogBox")?.Text ?? "";
    if (!gateLog.Contains("取消勾选") || !gateLog.Contains("材质"))
        throw new Exception($"the uncheck must say which tier it needs: {gateLog}");

    GTier(RiskTier.Safe);
    if (FxBoxes.Any(n => GateBox(n).IsChecked == true))
        throw new Exception("dropping to safe must untick shader/mesh too");

    // Stale-tick honesty: unchecking the texture master box must clear the downscale mode,
    // otherwise TextureEnabled => Texture || TextureDownscale keeps compressing silently.
    GTier(RiskTier.Material);
    GateBox("CompressTexCheck").IsChecked = true;
    GateBox("TexDownscaleCheck").IsChecked = true;
    Dispatcher.UIThread.RunJobs();
    GateBox("CompressTexCheck").IsChecked = false;
    Dispatcher.UIThread.RunJobs();
    if (GateBox("TexDownscaleCheck").IsChecked == true)
        throw new Exception("unchecking 同分辨率 must also uncheck 降分辨率 (stale-tick bug)");

    // Impact lines: mode annotation for textures (downscale supersedes same-res — a file can only
    // ever be in one of the two rows), per-kind counts, and the compact form for the status bar.
    var fmtPlan = new PsRules.PatchPlan();
    fmtPlan.Changes.Add(new PsRules.PlannedChange("a.fxgraph", PsRules.StrategyKind.SimplifyGraph, 10, "compression", PsRules.RiskTier.Fx, true));
    fmtPlan.Changes.Add(new PsRules.PlannedChange("b.dds", PsRules.StrategyKind.CompressDds, 10, "compression", PsRules.RiskTier.Material, true));
    fmtPlan.Changes.Add(new PsRules.PlannedChange("c.pet", PsRules.StrategyKind.NullPet, 10, "fx", PsRules.RiskTier.Fx, true));
    var fmtOptions = new PsRules.CompressionOptions { Shader = true, Texture = true, TextureDownscale = true };
    var detail = MainWindow.ImpactDetail(fmtPlan, fmtOptions, PsRules.BlankStyle.Template, shortForm: false);
    if (!detail.Contains("shader 精简 / graphs simplified:1") || !detail.Contains("贴图·降分辨率") ||
        detail.Contains("同分辨率") || !detail.Contains("置空·合法空资源 / blanks → valid empty resource:1"))
        throw new Exception($"impact lines wrong: {detail}");
    var compact = MainWindow.ImpactDetail(fmtPlan, fmtOptions, PsRules.BlankStyle.Template, shortForm: true);
    if (compact != "shader 1 · 贴图降分 1 · 空资源 1")
        throw new Exception($"compact impact line wrong: {compact}");

    // Neutral exit state so later regions see the same defaults this suite always started with.
    foreach (var name in FxBoxes.Concat(TexBoxes))
        GateBox(name).IsChecked = false;
    GTier(RiskTier.Safe);
}

// ---------------------------------------------------------------------------
// shader 白名单:勾选才出现、默认折叠、取消勾选落盘、全勾即不限定
// ---------------------------------------------------------------------------
{
    var wlWindow = new MainWindow();
    var wlTier = wlWindow.FindControl<ComboBox>("TierBox") ?? throw new Exception("TierBox missing");
    var wlStyle = wlWindow.FindControl<ComboBox>("BlankStyleBox") ?? throw new Exception("BlankStyleBox missing");
    var wlShader = wlWindow.FindControl<CheckBox>("CompressShaderCheck") ?? throw new Exception("CompressShaderCheck missing");
    var wlBox = wlWindow.FindControl<Expander>("ShaderWhitelistBox") ?? throw new Exception("ShaderWhitelistBox missing");
    var wlSummary = wlWindow.FindControl<TextBlock>("ShaderWhitelistSummary") ?? throw new Exception("ShaderWhitelistSummary missing");
    var wlSearch = wlWindow.FindControl<TextBox>("ShaderWhiteSearchBox") ?? throw new Exception("ShaderWhiteSearchBox missing");
    // The scan is the only part that needs a client index; everything downstream runs for real.
    var wlSeed = typeof(MainWindow).GetMethod("ShowShaderWhitelistEntries",
        BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("ShowShaderWhitelistEntries missing");
    // 真词条名 + 一个表外名:行名要么逐字来自实测表,要么退回磁盘原名——绝不造词。
    // graphs 桶放两张同目录图,才能验「半选」的桶/组三态。
    List<PsCore.CompressionPlanner.ShaderWhitelistEntry> Entries() =>
    [
        new("metadata/effects/graphs/general/masks/mask_fresnelstatic.fxgraph", 244_000, 32_000),
        new("metadata/effects/graphs/general/masks/mask_texturestatic.fxgraph", 390_000, 47_000),
        new("metadata/effects/spells/fire/glow_a.fxgraph", 120_000, 18_000),
        new("metadata/materials/environment/rainshader.fxgraph", 128_000, 21_000),
        new("metadata/terrain/leagues/abyss/angular_drag.fxgraph", 100_000, 20_000)
    ];
    var wlRowsField = typeof(MainWindow).GetField("_shaderRows",
        BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("_shaderRows missing");
    List<ShaderWhiteRow> Rows() => ((System.Collections.IEnumerable)wlRowsField.GetValue(wlWindow)!)
        .Cast<ShaderWhiteRow>().ToList();
    void WlStyle(WriteStrategy s)
    {
        wlStyle.SelectedItem = wlStyle.Items!.OfType<WriteStrategyItem>().First(i => i.Strategy == s);
        Dispatcher.UIThread.RunJobs();
    }
    void WlTier(RiskTier t)
    {
        wlTier.SelectedItem = TierItem.For(t);
        Dispatcher.UIThread.RunJobs();
    }
    string Settings() => File.ReadAllText(Path.Combine(home, "settings.json"));

    // Hidden unless the strategy compresses and the shader box is ticked.
    WlStyle(WriteStrategy.Template);
    WlTier(RiskTier.Fx);
    if (wlBox.IsVisible)
        throw new Exception("the whitelist must stay hidden for a non-compression strategy");
    WlStyle(WriteStrategy.CompressThenTemplate);
    if (wlBox.IsVisible)
        throw new Exception("the whitelist must stay hidden while the shader box is unticked");

    // Ticking lists it — folded by default, because the accepted set runs to hundreds of rows.
    wlShader.IsChecked = true;
    Dispatcher.UIThread.RunJobs();
    if (!wlBox.IsVisible)
        throw new Exception("checking shader compression must list the whitelist");
    if (wlBox.IsExpanded)
        throw new Exception("the whitelist starts folded by default");

    wlSeed.Invoke(wlWindow, new object[] { Entries() });
    Dispatcher.UIThread.RunJobs();
    if (!wlSummary.Text!.Contains("5/5"))
        throw new Exception($"count after seeding: {wlSummary.Text}");
    if (Rows().Any(r => !r.IsSelected))
        throw new Exception("every row is ticked by default (默认全勾)");

    // 一级:用途桶(按文件数排序)→ 行。graphs 桶两张排第一;行上灰字=目录组键,散图桶留空。
    var wlBuckets = (System.Collections.Generic.IList<ShaderWhiteBucketNode>)typeof(MainWindow)
        .GetField("_shaderBuckets", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(wlWindow)!;
    if (wlBuckets.Count != 4)
        throw new Exception($"expected four purpose buckets, got {wlBuckets.Count}: {string.Join(" | ", wlBuckets.Select(b => b.Label))}");
    if (wlBuckets[0].Label != "通用著色图" || wlBuckets[0].FileCount != 2 || wlBuckets[0].Rows.Count != 2 ||
        wlBuckets[0].Rows[0].DirKey != "general/masks" || !wlBuckets[0].Rows[0].HasDirKey ||
        !wlBuckets.Any(b => b.Label == "技能特效") || !wlBuckets.Any(b => b.Label == "联赛地形") ||
        wlBuckets.First(b => b.Key == "materials").Rows[0].HasDirKey)
        throw new Exception($"bucket/row structure wrong: {string.Join(" | ", wlBuckets.Select(b => $"{b.Label}({b.FileCount})"))}");
    // 桶内按路径排序:同目录相邻(两张 masks 挨着)。
    if (wlBuckets[0].Rows[0].Path.Contains("masks") != wlBuckets[0].Rows[1].Path.Contains("masks"))
        throw new Exception("rows inside a bucket must sort by path so same-directory entries stay adjacent");
    // 折叠是默认;外层白名单展开时桶也是折着的,搜索才会自动摊开。
    if (wlBuckets.Any(b => b.IsExpanded))
        throw new Exception("whitelist buckets must start folded");

    // 每行都有繁体名(查无此名退回磁盘原名):zh 优先时主标签=中文名、副标签=文件名。
    var fresnel = Rows().First(r => r.Path.Contains("mask_fresnelstatic"));
    if (fresnel.Label != "靜態菲涅爾遮罩著色器" || fresnel.LabelSecondary != "mask_fresnelstatic.fxgraph" ||
        !fresnel.NameTip.Contains("新译"))
        throw new Exception($"shipped 繁體 name not on the row: {fresnel.Label}");
    var noName = Rows().First(r => r.Path.Contains("glow_a"));
    if (noName.Label != "glow_a.fxgraph" || noName.HasSecondary)
        throw new Exception($"unknown name must fall back to the disk filename, not invent one: {noName.Label}");
    if (!noName.NameTip.Contains("查无"))
        throw new Exception($"fallback row must say the table has no entry: {noName.NameTip}");

    // Unticking one row persists the exclusion and the header moves.
    Rows().First(r => r.Path.Contains("rainshader")).IsSelected = false;
    Dispatcher.UIThread.RunJobs();
    if (!Settings().Contains("\"ShaderExcluded\"") || !Settings().Contains("rainshader"))
        throw new Exception($"unticking a row must persist: {Settings()}");
    if (!wlSummary.Text!.Contains("4/5"))
        throw new Exception($"count after untick: {wlSummary.Text}");
    // 整桶退空 = false;两行桶里退一行 = 半选 null(桶计数不缩水,三态从行上汇)。
    var materialBucket = wlBuckets.First(b => b.Key == "materials");
    if (materialBucket.IsSelected != false)
        throw new Exception("a fully unticked single-row bucket must read false, not indeterminate");
    var graphsBucket = wlBuckets[0];
    Rows().First(r => r.Path.Contains("mask_fresnelstatic")).IsSelected = false;
    Dispatcher.UIThread.RunJobs();
    if (graphsBucket.IsSelected != null)
        throw new Exception("a half-unticked bucket must be three-state (indeterminate)");
    if (!wlSummary.Text!.Contains("3/5"))
        throw new Exception($"count after second untick: {wlSummary.Text}");

    // A reopened window carries the exclusion before any scan has run — the unscanned list is
    // not an empty whitelist, and the plan gate does not wait for the GUI.
    var wlReopen = new MainWindow();
    var wlReopenSummary = wlReopen.FindControl<TextBlock>("ShaderWhitelistSummary")!;
    if (!wlReopenSummary.Text!.Contains("已剔除 2"))
        throw new Exception($"reopened whitelist must show its carried exclusions: {wlReopenSummary.Text}");

    // All ticked again means unrestricted: no path survives in settings (the key itself stays as
    // JSON null, the same shape as the other optional fields).
    foreach (var name in new[] { "rainshader", "mask_fresnelstatic" })
        Rows().First(r => r.Path.Contains(name)).IsSelected = true;
    Dispatcher.UIThread.RunJobs();
    if (Settings().Contains("rainshader") || Settings().Contains("mask_fresnelstatic"))
        throw new Exception("all-ticked must store no exclusions");

    // Search filters the rows inside the buckets and auto-expands the matches (a hit hidden in a
    // folded bucket would make the box useless); clearing the query folds back to the default.
    // 用繁体名搜:命中行藏在折叠桶里也必须被摊开,否则中文名没法当检索入口。
    wlSearch.Text = "降雨";
    Dispatcher.UIThread.RunJobs();
    if (wlBuckets.Count != 1 || !wlBuckets[0].IsExpanded || wlBuckets[0].Rows.Count != 1)
        throw new Exception($"search must filter and auto-expand: {wlBuckets.Count} buckets");
    // 目录键也是检索入口(搜 masks 命中两张遮罩图)。
    wlSearch.Text = "general/masks";
    Dispatcher.UIThread.RunJobs();
    if (wlBuckets.Count != 1 || wlBuckets[0].Rows.Count != 2)
        throw new Exception($"searching a dir key must hit its rows: {wlBuckets.Count} buckets");
    wlSearch.Text = "";
    Dispatcher.UIThread.RunJobs();
    if (wlBuckets.Count != 4 || wlBuckets.Any(b => b.IsExpanded))
        throw new Exception("clearing search must restore the folded four-bucket list");

    // 语言开关只互换主/副标签(中文名 ↔ 磁盘原名),名与勾选状态都不丢。
    var wlLang = wlWindow.FindControl<ComboBox>("LanguageBox")!;
    object LangItem(string id) => ((System.Collections.IEnumerable)wlLang.ItemsSource!)
        .Cast<object>().First(i => ((dynamic)i).Id == id);
    wlLang.SelectedItem = LangItem("en");
    Dispatcher.UIThread.RunJobs();
    var fresnelEn = Rows().First(r => r.Path.Contains("mask_fresnelstatic"));
    if (fresnelEn.Label != "mask_fresnelstatic.fxgraph" || fresnelEn.LabelSecondary != "靜態菲涅爾遮罩著色器")
        throw new Exception($"en-first must lead with the disk filename: {fresnelEn.Label}");
    wlLang.SelectedItem = LangItem("zh");
    Dispatcher.UIThread.RunJobs();
    if (Rows().First(r => r.Path.Contains("mask_fresnelstatic")).Label != "靜態菲涅爾遮罩著色器")
        throw new Exception("switching back must restore the 繁體 label");

    // 桶头行勾选走真实处理器:一次点击整桶退,再一次点击整桶勾回。
    // (语言切换/搜索会重建节点树,桶对象必须现取——旧引用已不在列表里。)
    var wlBucketClick = typeof(MainWindow).GetMethod("OnShaderWhiteBucketClick",
        BindingFlags.Instance | BindingFlags.NonPublic)!;
    var graphsBox = new CheckBox { DataContext = wlBuckets[0], IsChecked = false };
    wlBucketClick.Invoke(wlWindow, new object?[] { graphsBox, new RoutedEventArgs() });
    Dispatcher.UIThread.RunJobs();
    if (!Settings().Contains("mask_fresnelstatic") || !Settings().Contains("mask_texturestatic") ||
        !wlSummary.Text!.Contains("3/5"))
        throw new Exception($"bucket untick must exclude the whole bucket: {wlSummary.Text}");
    var spellsBucket = wlBuckets.First(b => b.Key == "spells");
    var spellsBox = new CheckBox { DataContext = spellsBucket, IsChecked = false };
    wlBucketClick.Invoke(wlWindow, new object?[] { spellsBox, new RoutedEventArgs() });
    Dispatcher.UIThread.RunJobs();
    if (!Settings().Contains("glow_a") || !wlSummary.Text!.Contains("2/5"))
        throw new Exception($"second bucket untick must stack on the first: {wlSummary.Text}");
    graphsBox.IsChecked = true;
    wlBucketClick.Invoke(wlWindow, new object?[] { graphsBox, new RoutedEventArgs() });
    spellsBox.IsChecked = true;
    wlBucketClick.Invoke(wlWindow, new object?[] { spellsBox, new RoutedEventArgs() });
    Dispatcher.UIThread.RunJobs();
    if (Settings().Contains("mask_fresnelstatic") || Settings().Contains("glow_a"))
        throw new Exception("re-ticking buckets must restore everything");

    // 全部取消: every row excluded at once (still untouched, never fallback-blanked);
    // 全部勾回: unrestricted again in one click.
    wlWindow.FindControl<Button>("ShaderWhiteUntickAllButton")!
        .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    if (!wlSummary.Text!.Contains("0/5") || !Settings().Contains("glow_a") || !Settings().Contains("angular_drag"))
        throw new Exception($"untick-all must exclude the whole list: {wlSummary.Text}");
    wlWindow.FindControl<Button>("ShaderWhiteTickAllButton")!
        .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    if (Settings().Contains("rainshader") || Settings().Contains("glow_a") || Settings().Contains("angular_drag"))
        throw new Exception("tick-all returns to unrestricted");

    // Unchecking and re-ticking the master box hides the list and folds it again (默认折叠).
    wlBox.IsExpanded = true;
    wlShader.IsChecked = false;
    Dispatcher.UIThread.RunJobs();
    if (wlBox.IsVisible)
        throw new Exception("unchecking shader compression must hide the whitelist");
    wlShader.IsChecked = true;
    Dispatcher.UIThread.RunJobs();
    if (!wlBox.IsVisible || wlBox.IsExpanded)
        throw new Exception("re-ticking must show the list, folded again");

    // The tier gate applies to the list too: an fx box the tier unticks takes its list with it.
    WlTier(RiskTier.Safe);
    if (wlBox.IsVisible)
        throw new Exception("dropping below fx must hide the whitelist with the unticked box");

    // Neutral exit state for the regions that follow.
    wlShader.IsChecked = false;
    WlStyle(WriteStrategy.Template);
}

// ---------------------------------------------------------------------------
// 贴图白名单:勾选贴图才出现、默认折叠、两级分组(桶→目录)、长尾合并、剔除落盘
// ---------------------------------------------------------------------------
{
    var tw = new MainWindow();
    var tTier = tw.FindControl<ComboBox>("TierBox")!;
    var tStyle = tw.FindControl<ComboBox>("BlankStyleBox")!;
    var tTex = tw.FindControl<CheckBox>("CompressTexCheck")!;
    var tDown = tw.FindControl<CheckBox>("TexDownscaleCheck")!;
    var tBox = tw.FindControl<Expander>("TextureWhitelistBox")!;
    var tSum = tw.FindControl<TextBlock>("TextureWhitelistSummary")!;
    var tSearch = tw.FindControl<TextBox>("TextureWhiteSearchBox")!;
    var tSeed = typeof(MainWindow).GetMethod("SeedTextureRows", BindingFlags.Instance | BindingFlags.NonPublic)!;
    var tBucketsField = typeof(MainWindow).GetField("_texBuckets", BindingFlags.Instance | BindingFlags.NonPublic)!;
    List<TextureBucketNode> TBuckets() => (List<TextureBucketNode>)((System.Collections.IEnumerable)tBucketsField.GetValue(tw)!).Cast<TextureBucketNode>().ToList();
    List<PsCore.CompressionPlanner.TextureWhitelistEntry> Entries()
    {
        var list = new List<PsCore.CompressionPlanner.TextureWhitelistEntry>();
        for (var i = 0; i < 8; i++) list.Add(new($"art/particles/environment_effects/act4/f{i}.dds", 128_000, 64_000));
        list.Add(new("art/particles/fxlib/tileables/a.dds", 60_000, 30_000));
        list.Add(new("art/particles/fxlib/pbr/b.dds", 60_000, 30_000));
        list.Add(new("art/particles/loose.dds", 40_000, 20_000));
        return list;
    }
    void TSet(WriteStrategy s) { tStyle.SelectedItem = tStyle.Items!.OfType<WriteStrategyItem>().First(i => i.Strategy == s); Dispatcher.UIThread.RunJobs(); }
    string Settings() => File.ReadAllText(Path.Combine(home, "settings.json"));

    // 贴图属材质档;勾上主框才列出,且默认折叠。
    TSet(WriteStrategy.CompressThenTemplate);
    tTier.SelectedItem = TierItem.For(RiskTier.Material);
    Dispatcher.UIThread.RunJobs();
    if (tBox.IsVisible) throw new Exception("texture whitelist must hide while the box is unticked");
    tTex.IsChecked = true;
    Dispatcher.UIThread.RunJobs();
    if (!tBox.IsVisible) throw new Exception("checking texture compression must list the whitelist");
    if (tBox.IsExpanded) throw new Exception("texture whitelist starts folded");

    tSeed.Invoke(tw, new object[] { Entries(), false });
    Dispatcher.UIThread.RunJobs();
    if (!tSum.Text!.Contains("11/11")) throw new Exception($"count: {tSum.Text}");

    // 两级:3 个桶(环境/共享/根),按文件数排序环境最大在前;共享里两个 <8 的小目录合并成「其他小目录」。
    var buckets = TBuckets();
    if (buckets.Count != 3) throw new Exception($"expected 3 buckets, got {buckets.Count}");
    if (buckets[0].Key != "environment") throw new Exception($"largest bucket should lead: {buckets[0].Key}");
    var shared = buckets.First(b => b.Key == "shared");
    if (shared.Groups.Count != 1 || shared.Groups[0].Display != "其他小目录")
        throw new Exception($"small dirs must merge into one tail group: {shared.Groups.Count}");
    if (shared.Groups[0].Rows.Count != 2) throw new Exception("tail group should hold both small-dir rows");
    var root = buckets.First(b => b.Key == "root");
    if (root.Groups.Count != 1 || root.Groups[0].Display != "根目录散图")
        throw new Exception($"root bucket should show its 繁體 group: {root.Groups[0].Display}");

    // 取消勾选一行 → 落盘 TextureExcluded;桶三态转半选。
    var env = buckets[0];
    env.Groups[0].Rows[0].IsSelected = false;
    Dispatcher.UIThread.RunJobs();
    if (!Settings().Contains("\"TextureExcluded\"") || !Settings().Contains("act4/f0.dds"))
        throw new Exception($"row untick must persist: {Settings()}");
    if (!tSum.Text!.Contains("10/11")) throw new Exception($"count after untick: {tSum.Text}");
    if (env.IsSelected != null) throw new Exception("bucket with one unticked row must be indeterminate");

    // 组级整退 → 桶整退(false);再勾回。
    var gclick = typeof(MainWindow).GetMethod("OnTextureGroupClick", BindingFlags.Instance | BindingFlags.NonPublic)!;
    var box2 = new CheckBox { DataContext = env.Groups[0], IsChecked = false };
    gclick.Invoke(tw, new object?[] { box2, new RoutedEventArgs() });
    Dispatcher.UIThread.RunJobs();
    if (env.IsSelected != false) throw new Exception("unticking the only group must make the bucket read false");

    // 模式切换共用一份名单:切降分辨率重种,已勾/已退状态与旧剔除都在(缓存里没有该模式时重扫,无游戏则不动)。
    tDown.IsChecked = true;
    Dispatcher.UIThread.RunJobs();

    // 搜索命中自动展开;清空恢复折叠。
    tSearch.Text = "loose";
    Dispatcher.UIThread.RunJobs();
    var rb = TBuckets();
    if (rb.Count != 1 || !rb[0].IsExpanded || !rb[0].Groups[0].IsExpanded)
        throw new Exception("search must filter to one bucket and auto-expand it");
    tSearch.Text = "";
    Dispatcher.UIThread.RunJobs();
    if (TBuckets().Count != 3 || TBuckets().Any(b => b.IsExpanded))
        throw new Exception("clearing search must restore the folded three-bucket list");

    // 全部取消 / 全部勾回。
    tw.FindControl<Button>("TextureWhiteUntickAllButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    if (!tSum.Text!.Contains("0/11")) throw new Exception($"untick-all: {tSum.Text}");
    tw.FindControl<Button>("TextureWhiteTickAllButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    if (Settings().Contains("act4/f0.dds")) throw new Exception("tick-all returns to unrestricted");

    // 主框解勾隐藏并复位折叠;中性退场。
    tTex.IsChecked = false;
    Dispatcher.UIThread.RunJobs();
    if (tBox.IsVisible || tBox.IsExpanded) throw new Exception("unchecking the box must hide+fold the list");
    TSet(WriteStrategy.Template);
    tTier.SelectedItem = TierItem.For(RiskTier.Safe);
    Dispatcher.UIThread.RunJobs();
}

// ---------------------------------------------------------------------------
// 忽略列表文本:保存 → 磁盘 → 重启读回
// ---------------------------------------------------------------------------
{
    // The list text is the storage: a prefix the player typed reaches disk on 保存, and a window
    // opened afterwards must show it again. Nothing else remembers it — the ticks on the effects tab
    // are re-derived from the preset, so this file is the only thing that survives a restart.
    var ownBox = window.FindControl<TextBox>("IgnoreBox") ?? throw new Exception("IgnoreBox missing");
    const string ownLine = "metadata/effects/spells/ground_effects/holy";
    var ignoreFile = Path.Combine(home, "ignore.txt");
    var diskBefore = File.Exists(ignoreFile) ? File.ReadAllText(ignoreFile) : "";
    ownBox.Text = string.Join(Environment.NewLine,
        (ownBox.Text ?? "").Split('\n').Where(line => line.Trim().Length > 0).Append(ownLine));
    Dispatcher.UIThread.RunJobs();
    // Typing is not saving: a session that gets abandoned must not leave lines behind on disk.
    if (File.Exists(ignoreFile) && File.ReadAllText(ignoreFile) != diskBefore)
        throw new Exception("editing the list must not write ignore.txt by itself");

    var saveIgnore = typeof(MainWindow).GetMethod("OnSaveIgnore",
        BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("OnSaveIgnore not found");
    saveIgnore.Invoke(window, new object?[] { null, null });
    if (!File.ReadAllText(ignoreFile).Contains(ownLine))
        throw new Exception($"保存 must put the player's own prefix on disk: {File.ReadAllText(ignoreFile)}");

    // Restart: the constructor reads that file (booting from the built-in defaults would show a list
    // that is not the one 应用 uses), and constructing a window still must not rewrite the settings.
    var settingsBefore = File.ReadAllText(Path.Combine(home, "settings.json"));
    var reopened = new MainWindow();
    var reopenedBox = reopened.FindControl<TextBox>("IgnoreBox")
                      ?? throw new Exception("IgnoreBox missing on a reopened window");
    if (!reopenedBox.Text!.Contains(ownLine))
        throw new Exception($"a reopened window must load the ignore list from disk: {reopenedBox.Text}");
    if (File.ReadAllText(Path.Combine(home, "settings.json")) != settingsBefore)
        throw new Exception("restoring the ignore list at startup must not rewrite the settings file");
}

// ---------------------------------------------------------------------------
// 遗留 bundle 面板:状态文件丢了以后,GUI 里那条死路的出口
// ---------------------------------------------------------------------------
{
    var orphanRoot = PsTests.TestIndexBuilder.NewRoot("ui-orphan");
    const string orphanAoPath = "metadata/effects/spells/fire/fireball.ao";
    var orphanIndex = PsTests.TestIndexBuilder.Build(Path.Combine(orphanRoot, "Bundles2"),
        new (string, byte[])[]
        {
            (orphanAoPath, Encoding.UTF8.GetBytes("version 1\nAddAttached( 'x' );\nKeepThis();\n"))
        });
    var orphanBundles = Path.Combine(orphanRoot, "Bundles2");
    var orphanGame = new PsCore.GameLocation(orphanRoot, orphanBundles, orphanIndex);
    var orphanService = new PsCore.AppService(new PsCore.AppPaths());   // same POE2SMOOTHER_HOME as the window
    var (orphanPack, _) = orphanService.BuildRules(orphanGame, "Orphan UI", "test");
    var orphanApplied = orphanService.Apply(new PsCore.ApplyRequest
    {
        Game = orphanGame,
        Pack = orphanPack,
        Preset = "safe"
    });

    gameField.SetValue(window, orphanGame);
    var panel = window.FindControl<Border>("OrphanBundlePanel")
                ?? throw new Exception("OrphanBundlePanel missing");
    var cleanButton = window.FindControl<Button>("OrphanCleanButton")
                      ?? throw new Exception("OrphanCleanButton missing");
    var cleanResult = window.FindControl<TextBlock>("OrphanCleanResult")
                      ?? throw new Exception("OrphanCleanResult missing");
    var orphanText = window.FindControl<TextBlock>("OrphanBundleText")
                     ?? throw new Exception("OrphanBundleText missing");

    // Bundles + state file = a live patch, not leftovers: nothing to offer here, 还原 owns it.
    refreshStatus.Invoke(window, null);
    Dispatcher.UIThread.RunJobs();
    if (panel.IsVisible)
        throw new Exception("the leftover panel must stay hidden while a state file explains the bundles");

    // Now the dead end as it actually happens: state.json gone, the client still reading our bundle.
    File.Delete(Path.Combine(home, "state.json"));
    refreshStatus.Invoke(window, null);
    Dispatcher.UIThread.RunJobs();
    if (!panel.IsVisible)
        throw new Exception("the leftover panel must appear when bundles exist with no state file");
    if (orphanText.Text?.Contains("1") != true)
        throw new Exception($"the panel should name how many files it found: {orphanText.Text}");

    // The cleanup scans the whole index on a background task. "Settled" = the button is live again
    // AND the result line says something new: SetBusy disables the button for the duration (a second
    // click would start a second scan), and waiting on the text is what proves the handler finished
    // rather than that the click merely landed.
    void PumpSettled(string before, string what)
    {
        for (var i = 0; i < 1200; i++)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
            if (cleanButton.IsEnabled && !string.Equals(cleanResult.Text, before, StringComparison.Ordinal))
                return;
        }

        throw new Exception($"the leftover cleanup never reported a result ({what}): {cleanResult.Text}");
    }

    var liveBeforeCleanup = File.ReadAllBytes(orphanIndex);
    var resultBeforeCleanup = cleanResult.Text ?? "";
    cleanButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    PumpSettled(resultBeforeCleanup, "leftover cleanup");

    // The whole point: these bundles ARE referenced, so the click must refuse to delete them and
    // say so, instead of turning every suppressed file into a dangling record like --force would.
    if (!Directory.Exists(Path.Combine(orphanBundles, "LibGGPK3")))
        throw new Exception($"referenced bundles must survive the cleanup, result was: {cleanResult.Text}");
    if (cleanResult.Text?.Contains("引用") != true && cleanResult.Text?.Contains("referenced") != true)
        throw new Exception($"the result has to say what it kept: {cleanResult.Text}");
    if (File.ReadAllBytes(orphanIndex).SequenceEqual(liveBeforeCleanup) != true)
        throw new Exception("the cleanup must not touch the index");
    using (var read = PsCore.IndexSession.OpenReadOnly(orphanIndex, orphanBundles))
    {
        read.TryGetFile(orphanAoPath, out var strippedRecord);
        var text = Encoding.UTF8.GetString(strippedRecord!.Read().ToArray());
        if (text.Contains("AddAttached"))
            throw new Exception("the suppression has to keep working after a refused cleanup");
    }

    // A genuine leftover (client replaced underneath us): nothing references it, so it goes.
    orphanService.Restore(new PsCore.RestoreRequest
    {
        Game = orphanGame,
        BackupPath = orphanApplied.BackupPath,
        Force = true
    });
    var leftoverDir = Path.Combine(orphanBundles, "LibGGPK3");
    Directory.CreateDirectory(leftoverDir);
    File.WriteAllText(Path.Combine(leftoverDir, "0.bundle.bin"), "leftover from an older client");
    var cleanIndexBytes = File.ReadAllBytes(orphanIndex);
    refreshStatus.Invoke(window, null);
    Dispatcher.UIThread.RunJobs();
    if (!panel.IsVisible)
        throw new Exception("an unreferenced leftover with no state file must also raise the panel");
    var resultBeforeSecond = cleanResult.Text ?? "";
    cleanButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    PumpSettled(resultBeforeSecond, "leftover cleanup 2");
    if (Directory.Exists(leftoverDir))
        throw new Exception($"an unreferenced leftover must be removed: {cleanResult.Text}");
    if (panel.IsVisible)
        throw new Exception("the panel must disappear once there is nothing left to clean");
    if (File.ReadAllBytes(orphanIndex).SequenceEqual(cleanIndexBytes) != true)
        throw new Exception("discarding a leftover must not rewrite the index");

    // The apply guard has to be off this case, which was the original complaint.
    gameField.SetValue(window, (PsCore.GameLocation?)null);
}

// ---------------------------------------------------------------------------
// 特效页整页滚动 + 日志清理按钮
// ---------------------------------------------------------------------------
{
    // The category list used to scroll inside the * row, so every pixel the compression panel
    // claimed was a pixel taken from the checkboxes. The page scrolls as one now: a single
    // DragScrollViewer must own both the panel and the list — that surface is also what the
    // left-button drag pans. Walking the logical tree (not the visual one) is deliberate:
    // this window has never been shown, so no template has run to build visual parents.
    static ILogical? PageScrollOf(Control c)
    {
        for (var l = c.GetLogicalParent(); l is not null; l = l.GetLogicalParent())
            if (l is DragScrollViewer)
                return l;
        return null;
    }

    var listScroll = PageScrollOf(window.FindControl<ItemsControl>("CategoryGroupList")
                                  ?? throw new Exception("CategoryGroupList missing"));
    var panelScroll = PageScrollOf(window.FindControl<Border>("CompressionPanel")
                                   ?? throw new Exception("CompressionPanel missing"));
    if (listScroll is null || !ReferenceEquals(listScroll, panelScroll))
        throw new Exception("the category list and the compression panel must scroll inside one page-level DragScrollViewer");

    // Fluent scrollbars auto-hide while idle; on a page that is one big scroll surface that
    // reads as "this window cannot scroll at all" — the player has no idea where the page ends.
    // Every page viewer therefore keeps its bar visible.
    foreach (var viewer in window.GetLogicalDescendants().OfType<DragScrollViewer>())
        if (ScrollViewer.GetAllowAutoHide(viewer))
            throw new Exception("page scrollbars must stay visible (AllowAutoHide=False) on every DragScrollViewer page");

    // Clearing the log is display-only by design: the box empties, the file keeps every line
    // (including the tidy-up record itself), and lines still arrive afterwards.
    var logBox = window.FindControl<TextBox>("LogBox") ?? throw new Exception("LogBox missing");
    var clearButton = window.FindControl<Button>("ClearLogButton") ?? throw new Exception("ClearLogButton missing");
    var appendLog = typeof(MainWindow).GetMethod("AppendLog", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?? throw new Exception("AppendLog missing");
    appendLog.Invoke(window, new object[] { "清理按钮自测行 / clear-button probe" });
    if (logBox.Text?.Contains("clear-button probe") != true)
        throw new Exception("the probe line should be visible before clearing");
    clearButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    if (!string.IsNullOrEmpty(logBox.Text))
        throw new Exception($"clearing must leave the box empty: {logBox.Text}");
    var fileLog = File.ReadAllText(Path.Combine(home, "logs", "app.log"));
    if (!fileLog.Contains("clear-button probe") || !fileLog.Contains("日志显示已清空"))
        throw new Exception("the file log must keep both the probe line and the tidy-up record");
    appendLog.Invoke(window, new object[] { "清空后仍可追加 / append after clear" });
    if (logBox.Text?.Contains("append after clear") != true)
        throw new Exception("the box must keep receiving lines after a clear");
}

window.Show();
Dispatcher.UIThread.RunJobs();
Console.WriteLine("GUI headless smoke test passed.");
