using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using PsCore;
using PsRules;

namespace PsApp;

public partial class MainWindow : Window
{
    private readonly AppPaths _paths = new();
    private readonly AppService _service;
    private readonly ProfileStore _profiles;
    private readonly AppSettings _settings;
    private readonly ObservableCollection<CategoryRow> _rows = [];
    private readonly ObservableCollection<CategoryGroupRow> _groups = [];

    private GameLocation? _game;
    private RulePack? _pack;
    private IgnoreList _ignore = IgnoreList.Default();
    private bool _loading;
    private bool _restoreArmed;
    private bool _applyArmed;
    private bool _materialConfirmed;
    // shader 白名单:扫描结果(缓存)、行集合、以及落盘的剔除路径。_shaderExcluded 独立于行集合,
    // 因为列表只有在扫过之后才存在——没扫描时旧存档里的剔除项必须原样保留、照常生效。
    private readonly ObservableCollection<ShaderWhiteRow> _shaderRows = [];
    private readonly ObservableCollection<ShaderWhiteBucketNode> _shaderBuckets = [];
    private readonly HashSet<string> _shaderBucketsExpanded = [];
    private List<CompressionPlanner.ShaderWhitelistEntry>? _shaderEntries;
    private bool _shaderScanning;
    private string? _shaderScanError;
    private List<string>? _shaderExcluded;
    private bool _shaderRowBulk;
    // 贴图白名单:同一套剔除机制,但两级分组(桶→目录),且命中集随模式变(同分辨率拒平滑
    // alpha、降分辨率转 BC3),故按模式缓存扫描结果。_texExcluded 一份两模式共用。
    private readonly ObservableCollection<TextureBucketNode> _texBuckets = [];
    private readonly Dictionary<bool, List<CompressionPlanner.TextureWhitelistEntry>> _texEntriesByMode = [];
    private List<CompressionPlanner.TextureWhitelistEntry>? _texCurrentEntries;
    private bool _texScanning;
    private string? _texScanError;
    private List<string>? _texExcluded;
    private bool _texBulk;
    private bool _texCurrentDownscale;
    private readonly Dictionary<string, bool> _texSelected = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _texBucketsExpanded = [];
    private readonly HashSet<string> _texGroupsExpanded = [];
    // 合并进「…小目录」组的阈值:长尾目录太多会把二级列表冲垮(贴图与 shader 白名单同规则)。
    private const int WhiteSmallGroupFloor = 8;

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = BuildInfo.Version;

        _service = new AppService(_paths);
        _profiles = new ProfileStore(_paths);
        _settings = SettingsStore.Load(_paths);
        CategoryGroupList.ItemsSource = _groups;

        // Read what is on disk before the box is filled from it: a window that booted from the
        // built-in defaults would show a list that is not the one 应用 uses, and pressing 保存 would
        // then quietly drop the player's own prefixes and notes. On startup we read it, when it exists.
        if (File.Exists(_paths.DefaultIgnorePath))
            _ignore = IgnoreList.Load(_paths.DefaultIgnorePath);

        // 恢复档位必须排在任何会触发 SaveSettings 的赋值之前,并且整个构造期间由 _loading 挡住
        // SelectionChanged:给 ComboBox 赋 ItemsSource/SelectedItem 会同步触发处理器,处理器里的
        // SaveSettings 读到还没恢复的档位,就会把用户保存的选择改写掉——85f908a 修的就是这个形状
        // (当时是复选框重启后静默丢失,下一次应用悄悄少屏蔽一批文件)。
        _loading = true;
        // Built from TierItem.For: the tier restored from settings has to compare equal to an item
        // in this list, so the labels must not be a second hand-written copy of the same text.
        TierBox.ItemsSource = new[]
        {
            TierItem.For(RiskTier.Safe),
            TierItem.For(RiskTier.Fx),
            TierItem.For(RiskTier.Material)
        };
        TierBox.SelectedItem = TierItem.For(_settings.EffectiveTier());
        BlankStyleBox.ItemsSource = new[]
        {
            WriteStrategyItem.For(WriteStrategy.Template),
            WriteStrategyItem.For(WriteStrategy.Empty),
            WriteStrategyItem.For(WriteStrategy.CompressionOnly),
            WriteStrategyItem.For(WriteStrategy.CompressThenTemplate),
            WriteStrategyItem.For(WriteStrategy.CompressThenEmpty)
        };
        BlankStyleBox.SelectedItem = WriteStrategyItem.For(_settings.EffectiveWriteStrategy());
        var compression = _settings.EffectiveCompression();
        CompressTexCheck.IsChecked = compression.Texture;
        TexDownscaleCheck.IsChecked = compression.TextureDownscale;
        CompressShaderCheck.IsChecked = compression.Shader;
        MeshLodCheck.IsChecked = compression.MeshLod;
        MeshDecimateCheck.IsChecked = compression.MeshDecimate;
        DecimateSlider.Value = compression.ClampedStrength;
        _shaderExcluded = compression.ShaderExcluded is { Count: > 0 } ? [.. compression.ShaderExcluded] : null;
        ShaderWhitelistList.ItemsSource = _shaderBuckets;
        _texExcluded = compression.TextureExcluded is { Count: > 0 } ? [.. compression.TextureExcluded] : null;
        TextureBucketList.ItemsSource = _texBuckets;
        UpdateCompressionUi();
        GroupFilterBox.ItemsSource = new[]
        {
            new GroupFilterItem("all", "全部 / All"),
            new GroupFilterItem("skills", "技能 / Skills"),
            new GroupFilterItem("mtx", "外观 / MTX"),
            new GroupFilterItem("monsters", "怪物 / Monsters"),
            new GroupFilterItem("leagues", "联赛 / Leagues"),
            new GroupFilterItem("environment", "环境 / Environment"),
            new GroupFilterItem("misc", "其他 / Misc")
        };
        GroupFilterBox.SelectedIndex = 0;

        RestoreScopeBox.ItemsSource = new[]
        {
            new RestoreScopeItem("全部还原(整档)/ Everything (whole index)", null),
            new RestoreScopeItem("只撤实验性(特效+材质)/ Experimental only",
                new HashSet<RiskTier> { RiskTier.Fx, RiskTier.Material }),
            new RestoreScopeItem("只撤材质 / Materials only",
                new HashSet<RiskTier> { RiskTier.Material }),
            new RestoreScopeItem("只撤脚本手术 / Script surgery only",
                new HashSet<RiskTier> { RiskTier.Safe })
        };
        RestoreScopeBox.SelectedIndex = 0;

        // The underlying tokens stay `safe`/`zh` etc. (they are what profiles, settings and the rule
        // pack's preset map use), but a bare English token in a Chinese UI is exactly the kind of
        // gap this round is closing — so the visible label is bilingual and the token is kept beside it.
        PresetBox.ItemsSource = new[]
        {
            new PresetItem("safe", "安全(默认)/ safe"),
            new PresetItem("clean", "干净 / clean"),
            new PresetItem("performance", "性能优先 / performance"),
            new PresetItem("full", "全部 / full")
        };
        LanguageBox.ItemsSource = new[]
        {
            new LanguageItem("zh", "中文在前 / Chinese first"),
            new LanguageItem("en", "英文在前 / English first")
        };
        SelectLanguage(_settings.Language);
        SelectPreset(_settings.LastPreset);

        DataDirBox.Text = _paths.Root;
        RulePackBox.Text = _paths.DefaultRulePackPath;
        LogPathBox.Text = AppLog.PathFor(_paths);
        // Every control write in the constructor stays inside the _loading window, and ahead of the
        // handlers that would react to it: Avalonia fires Checked/Changed for programmatic assignment
        // too, and a handler firing here reaches SaveSettings — 85f908a was a restored checkbox whose
        // value silently vanished because it was written outside this window.
        IgnoreBox.Text = string.Join(Environment.NewLine, _ignore.Prefixes);
        _loading = false;
        // Old saves (pre-gating) could hold ticks their tier never honored; a restored apply that
        // shows "367 active" must not keep pretending textures were on. Unchecks them and logs why
        // (once — the corrected state is persisted).
        NormalizeCompressionTiers("启动恢复 / startup");

        LogBox.Text = string.Join(Environment.NewLine, AppLog.ReadTail(_paths, 120));
        RefreshProfiles();

        Opened += OnOpened;
        Closing += (_, _) => SaveSettings();
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        await DetectAsync();
    }

    private async Task DetectAsync()
    {
        SetBusy(true, "检测中… / Detecting…");
        try
        {
            var candidates = await Task.Run(GameLocator.FindCandidates);
            _game = candidates.FirstOrDefault(c => c.IsSteamBundles) ?? candidates.FirstOrDefault();

            if (_game == null)
            {
                GamePathBox.Text = "";
                KindText.Text = "";
                StatusText.Text = "未找到 PoE2 客户端（Steam 版 / 独立客户端）。 / No PoE2 client found (Steam or standalone).";
                AppendLog("No PoE2 client found. Use 浏览/Browse to pick Bundles2/_.index.bin or Content.ggpk, " +
                          "or set POE2_INDEX / POE2_GGPK.");
                return;
            }

            ShowDetectedGame();

            if (File.Exists(_paths.DefaultRulePackPath))
                LoadPack(_paths.DefaultRulePackPath);
            else
                await BuildRulesAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"检测失败 / Detect failed: {ex.Message}";
            LogFailure("定位游戏", ex);
        }
        finally
        {
            SetBusy(false, null);
            RefreshStatus();
        }
    }

    private void ShowDetectedGame()
    {
        if (_game == null)
            return;

        GamePathBox.Text = _game.TargetPath;
        _settings.LastTargetPath = _game.TargetPath;
        SaveSettings();
        UpdateKindText();
        AppendLog($"已定位游戏「{_game.KindLabel}」: {_game.TargetPath} / detected [{_game.KindLabel}]: {_game.TargetPath}");
    }

    private static string GetKindLabel(GameLocation game)
        => game.IsGgpk ? "独立客户端 / standalone" : "Steam";

    private void UpdateKindText()
    {
        if (_game == null)
        {
            KindText.Text = "";
            return;
        }

        KindText.Text = _game.IsGgpk
            ? "类型 / Type: 独立客户端 Content.ggpk（实验性：写入不可原子回滚，过程中不要结束进程） / " +
              "standalone Content.ggpk (experimental: writes are not atomic — do not kill the process)"
            : "类型 / Type: Steam · Bundles2/_.index.bin";
    }

    private async void OnBrowse(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "选择 Bundles2/_.index.bin 或 Content.ggpk / Pick Bundles2/_.index.bin or Content.ggpk",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("PoE2 数据文件 / PoE2 data file") { Patterns = ["*.bin", "*.ggpk"] },
                    FilePickerFileTypes.All
                ]
            });

            if (files.Count == 0)
                return;

            var path = files[0].TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                SetStatus("无法解析所选路径 / could not resolve the selected path", warn: true);
                return;
            }

            UseManualTarget(path);
        }
        catch (Exception ex)
        {
            SetStatus($"选择失败 / Selection failed: {ex.Message}", warn: true);
            LogFailure("选择游戏路径", ex);
        }
    }

    private void UseManualTarget(string path)
    {
        GameLocation location;
        try
        {
            location = GameLocator.FromManualPath(path);
        }
        catch (Exception ex)
        {
            SetStatus($"路径不可用 / unsupported path: {ex.Message}", warn: true);
            return;
        }

        _game = location;
        _pack = null;
        // Different target, different graphs: a cached whitelist from the old client would tick
        // boxes for paths that may not exist here.
        InvalidateShaderWhitelistScan();
        InvalidateTextureWhitelistScan();
        ShowDetectedGame();
        SetStatus($"已选择 / selected: {location.KindLabel} · {location.TargetPath}");
        RefreshStatus();
    }

    private void OnElevate(object? sender, RoutedEventArgs e)
    {
        SaveSettings();
        if (Elevation.TryRelaunchElevated(out var error))
        {
            Close();
            return;
        }

        SetStatus($"无法提权 / cannot elevate: {error}", warn: true);
    }

    private static bool IsAccessDenied(Exception ex)
    {
        for (Exception? current = ex; current != null; current = current.InnerException)
        {
            if (current is UnauthorizedAccessException)
                return true;
        }

        return false;
    }

    private void ShowElevationHint()
    {
        if (Elevation.CanRelaunch)
        {
            ElevateButton.IsVisible = true;
            SetStatus("写入游戏目录被拒绝：需要管理员权限，请点右上角“以管理员身份重启”。 / " +
                      "Access denied — administrator rights are needed. Use “Run as admin”.", warn: true);
        }
        else
        {
            SetStatus("写入游戏目录被拒绝：请以管理员身份重新启动本工具。 / " +
                      "Access denied — restart this tool as administrator.", warn: true);
        }

        AppendLog("写入游戏目录被拒绝:装在 Program Files 下的 Steam/独立客户端需要管理员权限。 / " +
                  "access denied while writing the game directory (a Steam/standalone install under Program Files needs elevation).");
    }

    private async Task BuildRulesAsync()
    {
        if (_game == null)
        {
            StatusText.Text = "请先检测游戏。 / Detect the game first.";
            return;
        }

        SetBusy(true, "生成规则包… / Building rule pack…");
        try
        {
            var (pack, stats) = await Task.Run(() =>
                _service.BuildRules(_game, "PoE2 Core Effects", "unknown"));

            RulePackStore.Save(pack, _paths.DefaultRulePackPath);
            // Merged, not replaced: pack.Ignore is always the built-in default list, and this box may
            // carry the player's own prefixes and comments — swapping it for the defaults would drop
            // them in silence, on disk, because the merged text is saved right below.
            IgnoreBox.Text = IgnoreList.AppendMissing(IgnoreBox.Text ?? "", pack.Ignore);
            _ignore = IgnoreList.FromLines((IgnoreBox.Text ?? "").Split('\n'));
            _ignore.Save(_paths.DefaultIgnorePath);

            _pack = pack;
            RefreshCategories();
            // A fresh pack means a fresh client scan: whitelist rows and their category labels
            // both derive from it.
            InvalidateShaderWhitelistScan();
            InvalidateTextureWhitelistScan();
            AppendLog($"规则包已生成:{stats.Rules} 条规则、{stats.Categories} 个类别、跳过 {stats.Skipped} 个不支持的路径 / " +
                          $"rule pack built: {stats.Rules} rules, {stats.Categories} categories, {stats.Skipped} skipped.");
            StatusText.Text = pack.RuleCount == 0
                ? "规则包为空：index 路径解析可能失败，请查看日志。/ Rule pack is empty: path parsing may have failed."
                : $"规则包已生成 / Rule pack built: {stats.Rules} rules.";
        }
        catch (Exception ex)
        {
            if (IsAccessDenied(ex))
            {
                ShowElevationHint();
            }
            else
            {
                StatusText.Text = $"生成规则包失败 / Build failed: {ex.Message}";
            }

            LogFailure("生成规则包", ex);
        }
        finally
        {
            SetBusy(false, null);
            RefreshStatus();
        }
    }

    private void LoadPack(string path)
    {
        try
        {
            _pack = RulePackStore.Load(path);
            RefreshCategories();
            InvalidateShaderWhitelistScan();
            InvalidateTextureWhitelistScan();
            AppendLog($"已载入规则包:{path} / rule pack loaded: {path}");
        }
        catch (Exception ex)
        {
            _pack = null;
            AppendLog($"规则包读取失败:{ex.Message} / failed to load rule pack: {ex.Message}");
        }
    }

    private void RefreshCategories()
    {
        _rows.Clear();

        if (_pack == null)
        {
            RefreshVisibleGroups();
            return;
        }

        var preset = PresetId() ?? "safe";
        var presetKnown = _pack.Presets.ContainsKey(preset);
        var patterns = _pack.Presets.TryGetValue(preset, out var p) ? p : ["*"];
        var language = LanguageId() ?? "zh";

        foreach (var category in _pack.Categories)
        {
            var (primary, secondary) = category.LabelPair(language);
            var row = new CategoryRow
            {
                Id = category.Id,
                Group = category.Group,
                Label = primary,
                LabelSecondary = secondary,
                EnglishCounts = language.Equals("en", StringComparison.OrdinalIgnoreCase),
                // Both languages, never just the displayed one: typing 火球 or stormblast should find
                // the same row regardless of what the language dropdown is set to.
                SearchText = string.Join(' ', new[]
                {
                    category.LabelFor("zh"), category.LabelFor("en"), category.Id, category.Group,
                    GroupLabel(category.Group),
                    // The pack's own zh as well: an old pack says 迷雾 while the shipped table now
                    // renders 迷霧, and a player who learned the name from the in-game Chinese text
                    // should still find the row by what they remember typing.
                    category.Label.GetValueOrDefault("zh") ?? ""
                }).ToLowerInvariant(),
                Count = category.Rules.Count,
                Paths = category.Rules.Select(r => r.Path).ToList(),
                IsSelected = patterns.Any(pattern => PresetSelector.Matches(category.Id, pattern))
            };
            row.PropertyChanged += (_, _) => UpdateSelectionText();
            _rows.Add(row);
        }

        RefreshVisibleGroups();

        var selectedCount = _rows.Count(r => r.IsSelected);
        if (!presetKnown)
        {
            SetStatus($"⚠ 预设 “{preset}” 不在规则包中,已按 * 全选 / preset “{preset}” not found in the rule pack — everything was selected.", warn: true);
        }
        else if (_rows.Count > 0 && selectedCount == 0)
        {
            SetStatus($"⚠ 预设 “{preset}” 未匹配任何类别(0/{_rows.Count}):换用 full、手动勾选或重新生成规则包 / preset “{preset}” matched 0 of {_rows.Count} categories — use “full”, tick rows, or rebuild rules.", warn: true);
        }
        else
        {
            SetStatus($"预设 {preset}:已选 {selectedCount}/{_rows.Count} 类 / {selectedCount}/{_rows.Count} categories selected.");
        }

        UpdateTierHint();
    }

    /// <summary>
    /// Tells the user how much the current tier is holding back, split by tier — the old single
    /// "experimental" number hid the fact that .mat and .pet were behind the same tick.
    /// </summary>
    private void UpdateTierHint()
    {
        if (_pack == null)
            return;

        // CompressionOnly blanks nothing, so a "blanking rules skipped at this tier" hint would be
        // misleading — the tier still gates compression, but no blanking rule is being held back.
        if (CurrentWriteStrategy == WriteStrategy.CompressionOnly)
            return;

        var selectedCount = _rows.Count(r => r.IsSelected);
        if (selectedCount == 0)
            return;

        var ids = _rows.Where(r => r.IsSelected).Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rules = _pack.Categories.Where(c => ids.Contains(c.Id)).SelectMany(c => c.Rules).ToList();
        var fx = rules.Count(r => r.Tier == RiskTier.Fx);
        var material = rules.Count(r => r.Tier == RiskTier.Material);
        var hidden = rules.Count(r => r.Tier > CurrentTier);
        if (hidden == 0)
            return;

        var detail = (fx, material) switch
        {
            (> 0, > 0) => $"特效 {fx} 条、材质 {material} 条 / {fx} effect and {material} material rules",
            (> 0, _) => $"特效 {fx} 条 / {fx} effect rules",
            _ => $"材质 {material} 条 / {material} material rules"
        };
        AppendLog($"当前风险档「{RiskTiers.ToKey(CurrentTier)}」跳过 {hidden} 条置空规则({detail})——换档可纳入 / " +
                  $"{hidden} blanking rules skipped at tier “{RiskTiers.ToKey(CurrentTier)}” ({detail}) — raise the tier to include them.");
    }

    private void RefreshVisibleGroups()
    {
        var query = (CategorySearchBox.Text ?? "").Trim();
        var groupId = (GroupFilterBox.SelectedItem as GroupFilterItem)?.Id ?? "all";

        _groups.Clear();

        var filtered = _rows
            .Where(row => groupId == "all" ||
                          row.Group.Equals(groupId, StringComparison.OrdinalIgnoreCase))
            .Where(row => Matches(query, row))
            .ToList();

        foreach (var group in filtered
                     .GroupBy(row => row.Group, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(group => GroupOrder(group.Key)))
        {
            _groups.Add(new CategoryGroupRow
            {
                Group = group.Key,
                Header = $"{GroupLabel(group.Key)} ({group.Count()})",
                Categories = new ObservableCollection<CategoryRow>(group)
            });
        }

        FilterEmptyText.IsVisible = _groups.Count == 0;
        FilterEmptyText.Text = _pack == null
            ? "无规则包 / No rule pack"
            : _rows.Count == 0
                ? "规则包为空 / Rule pack is empty"
                : "没有匹配的类别 / No matching categories";
        UpdateSelectionText();
    }

    private static bool Matches(string query, CategoryRow row)
    {
        if (query.Length == 0)
            return true;

        return row.SearchText.Contains(query.ToLowerInvariant()) ||
               row.Paths.Any(path => path.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private void UpdateSelectionText()
    {
        if (_pack == null)
        {
            SelectionText.Text = "无规则包 / No rule pack";
            return;
        }

        var selected = _rows.Count(r => r.IsSelected);
        var visible = _groups.Sum(g => g.Categories.Count);
        foreach (var group in _groups)
            group.UpdateSelectionState();
        if (_rows.Count > 0 && selected == 0)
        {
            SelectionText.Foreground = Brush.Parse("#E5A64A");
            SelectionText.Text = $"已选 0/{_rows.Count} · 预设未匹配任何类别:勾选类别或切换预设 / preset matches nothing — tick rows or switch preset";
            return;
        }

        SelectionText.Foreground = Brush.Parse("#AAB2C0");
        SelectionText.Text = $"已选 {selected}/{_rows.Count} · 显示 {visible}/{_rows.Count} / selected";
    }

    private static int GroupOrder(string group) => group.ToLowerInvariant() switch
    {
        "skills" => 0,
        "mtx" => 1,
        "monsters" => 2,
        "leagues" => 3,
        "environment" => 4,
        "misc" => 5,
        _ => 9
    };

    private static string GroupLabel(string group) => group.ToLowerInvariant() switch
    {
        "skills" => "技能 / Skills",
        "mtx" => "外观 / MTX",
        "monsters" => "怪物 / Monsters",
        "leagues" => "联赛 / Leagues",
        "environment" => "环境 / Environment",
        "misc" => "其他 / Misc",
        _ => group
    };

    private async void OnBuildRules(object? sender, RoutedEventArgs e)
    {
        await BuildRulesAsync();
    }

    private async void OnDetect(object? sender, RoutedEventArgs e)
    {
        await DetectAsync();
    }

    private void OnRefresh(object? sender, RoutedEventArgs e)
    {
        RefreshStatus();
    }

    private async void OnApply(object? sender, RoutedEventArgs e)
    {
        if (_game == null || _pack == null)
        {
            StatusText.Text = "请先检测游戏并生成规则包。 / Detect the game and build rules first.";
            return;
        }

        // Parsed now, persisted only once the write actually starts: the material panel and the
        // four-second arm both return early, and an abandoned apply must not leave edited ignore
        // lines on disk.
        _ignore = IgnoreList.FromLines((IgnoreBox.Text ?? "").Split('\n'));

        var selected = _rows.Where(r => r.IsSelected).Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (selected.Count == 0)
        {
            StatusText.Text = "没有选择任何类别。 / No categories selected.";
            return;
        }

        var request = new ApplyRequest
        {
            Game = _game,
            Pack = _pack,
            RulePackPath = _paths.DefaultRulePackPath,
            Preset = PresetId() ?? "safe",
            Ignore = _ignore,
            MaxTier = CurrentTier,
            WriteStrategy = CurrentWriteStrategy,
            Compression = CurrentCompression,
            CategoryFilter = selected
        };

        // Material blanking and render compression each get their own confirmation with real
        // numbers, replacing the four-second arm: they are the stricter gates, and clicking 应用
        // twice after an explicit panel would only train people to click through it.
        var compressionStrategy = WriteStrategies.IsCompressionContaining(CurrentWriteStrategy);
        if (!_materialConfirmed && (request.MaxTier == RiskTier.Material || compressionStrategy))
        {
            SetBusy(true, "计算影响… / Planning");
            PatchPlan preview;
            try
            {
                preview = await Task.Run(() => _service.BuildPlan(request));
            }
            finally
            {
                SetBusy(false, null);
            }

            // Material-tier compression (textures) is not blanking: count material blanking
            // separately so the panel never claims compressed files were emptied.
            var blanked = preview.Changes
                .Where(c => c.Tier == RiskTier.Material && !CompressionOptions.IsCompressionStrategy(c.Strategy))
                .ToList();

            if (blanked.Count > 0)
            {
                var blankedAs = CurrentBlankStyle == BlankStyle.Template
                    ? "替换成合法的最小空材质(原内容消失,但引用者能正常加载)"
                    : "替换成 0 字节文件(旧行为:引用它的东西会加载失败)";
                var blankedAsEn = CurrentBlankStyle == BlankStyle.Template
                    ? "with a minimal valid empty material (original content gone, referrers still load it)"
                    : "with a 0-byte file (old behaviour: whatever references it fails to load)";
                var blankedBytes = blanked.Sum(c => c.Size);
                var otherFiles = preview.Changes.Count - preview.MaterialFiles;
                var matImpact = ImpactDetail(preview, request.Compression, request.BlankStyle, shortForm: false);
                MaterialConfirmText.Text =
                    $"这个档位会把 {blanked.Count} 个 .mat 材质{blankedAs}" +
                    $"(丢弃 {Sizes.FormatBytes(blankedBytes)} 原始内容)," +
                    $"外加 {otherFiles} 个其它文件。本次共变更 {preview.Changes.Count} 个文件:\n{matImpact} / " +
                    $"This tier blanks {blanked.Count} .mat materials {blankedAsEn} " +
                    $"({Sizes.FormatBytes(blankedBytes)} of original content discarded), " +
                    $"plus {otherFiles} other files. {preview.Changes.Count} files change in total — breakdown in the lines above.";
                MaterialConfirmWarning.Text =
                    "材质被置空后,普通渲染(地面/角色/物体)可能一起变黑或缺失;工具会先备份,之后可以只撤销材质。 / " +
                    "Blanking materials can also black out ordinary rendering (ground, characters, objects). A backup is always written first, and materials can be restored on their own afterwards.";
                MaterialConfirmButton.Content = "确认置空材质 / Confirm material blanking";
                MaterialConfirmPanel.IsVisible = true;
                SetStatus("请在下方确认材质档变更。 / Confirm material-tier changes in the panel below.", warn: true);
                AppendLog("等待材质确认 / waiting for material confirmation");
                return;
            }

            if (compressionStrategy && (preview.CompressionFiles > 0 || preview.CompressionFallbackFiles > 0))
            {
                var fallbackZh = preview.CompressionFallbackFiles > 0
                    ? $"其中 {preview.CompressionFallbackFiles} 个无法压缩,回退置空。"
                    : "";
                var fallbackEn = preview.CompressionFallbackFiles > 0
                    ? $" {preview.CompressionFallbackFiles} of them cannot be compressed and fall back to blanking."
                    : "";
                // Say it here rather than let the whitelist removals hide inside "ignored": these
                // files are untouched because the player unticked them.
                var whitelistZh = preview.WhitelistIgnoredCount > 0
                    ? $"另有 {preview.WhitelistIgnoredCount} 个 shader 图已从白名单剔除,完全不处理。"
                    : "";
                var whitelistEn = preview.WhitelistIgnoredCount > 0
                    ? $" {preview.WhitelistIgnoredCount} graphs unticked from the shader whitelist stay completely untouched."
                    : "";
                // Full per-kind accounting, not just the compression count: this apply also writes
                // blanking/script changes, and "367 active" with no breakdown is what read as a bug.
                var impact = ImpactDetail(preview, request.Compression, request.BlankStyle, shortForm: false);
                MaterialConfirmText.Text =
                    $"本次应用将变更 {preview.Changes.Count} 个文件" +
                    $"(其中 {preview.CompressionFiles} 个做渲染压缩:保留视觉、降低负载):\n{impact}\n" +
                    $"{fallbackZh}{whitelistZh}实验性,需实机验证。 / " +
                    $"This apply changes {preview.Changes.Count} files ({preview.CompressionFiles} " +
                    $"render-compressed: visuals kept, cheaper to render): breakdown above.{fallbackEn}{whitelistEn} " +
                    "Experimental — verify in game.";
                MaterialConfirmWarning.Text =
                    "渲染压缩是实验性的:压缩后的特效需实机验证;工具会先备份,之后可以还原。 / " +
                    "Render compression is experimental: verify the compressed effects in game. A backup is always written first, and you can restore afterwards.";
                MaterialConfirmButton.Content = "确认压缩 / Confirm compression";
                MaterialConfirmPanel.IsVisible = true;
                SetStatus("请在下方确认渲染压缩变更。 / Confirm render-compression changes in the panel below.", warn: true);
                AppendLog("等待压缩确认 / waiting for compression confirmation");
                return;
            }
        }

        if (!_applyArmed && !_materialConfirmed)
        {
            _applyArmed = true;
            ApplyButton.Content = "再次点击应用 / Confirm apply";
            StatusText.Text = "再次点击“应用”以确认。 / Click Apply again to confirm.";
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                _applyArmed = false;
                ApplyButton.Content = "应用 / Apply";
            };
            timer.Start();
            return;
        }

        _applyArmed = false;
        ApplyButton.Content = "应用 / Apply";
        _ignore.Save(_paths.DefaultIgnorePath);

        SetBusy(true, "应用中… / Applying…");
        try
        {
            var progress = new Progress<PatchProgress>(p =>
            {
                StatusText.Text = $"应用 {p.Done}/{p.Total} · {p.Phase} / Applying";
            });

            var result = await Task.Run(() => _service.Apply(request, progress));
            var plan = result.Plan;
            if (result.AlreadyApplied)
            {
                // Not a failure, not "nothing applied": the live patch already is byte-for-byte
                // this plan. Say it plainly instead of the warning that a 0-change plan would hit.
                AppendLog($"重复应用内容一致:{plan.Unchanged.Count} 个文件的替换字节与当前生效补丁完全相同——未重写、未新增备份,index 与状态未动 / " +
                          $"identical re-apply: {plan.Unchanged.Count} files already carry the exact bytes; nothing rewritten, no new backup.");
                SetStatus($"已是最新 / already up to date — {plan.Unchanged.Count} 个文件无需重写,游戏不会变化,无需重启 / patch already matches this plan byte-for-byte; no restart needed.");
                return;
            }
            var attempted = plan.Changes.Count + plan.Unchanged.Count + plan.Ignored.Count
                + plan.Missing.Count + plan.Unsupported.Count + plan.SkippedExperimental.Count;
            var whitelistNote = plan.WhitelistIgnoredCount > 0
                ? $"(含白名单剔除 {plan.WhitelistIgnoredCount})"
                : "";
            var buckets = $"未变 {plan.Unchanged.Count} / unchanged · 忽略 {plan.Ignored.Count}{whitelistNote} / ignored · " +
                          $"缺失 {plan.Missing.Count} / missing · 不支持 {plan.Unsupported.Count} / unsupported · " +
                          $"实验 {plan.SkippedExperimental.Count} / experimental " +
                          $"(特效 {plan.SkippedFxCount} · 材质 {plan.SkippedMaterialCount})";

            if (plan.Changes.Count > 0)
            {
                var impact = ImpactDetail(plan, request.Compression, request.BlankStyle, shortForm: true);
                AppendLog($"已写入 {plan.Changes.Count} 个文件[{impact}](内容未变 {plan.Unchanged.Count}、被风险档跳过 {plan.SkippedExperimental.Count})。备份:{result.BackupPath} / " +
                          $"applied {plan.Changes.Count} files [{impact}]; unchanged={plan.Unchanged.Count}, skipped at this tier={plan.SkippedExperimental.Count}; backup={result.BackupPath}");
                SetStatus($"应用完成 / applied — {plan.Changes.Count}/{attempted} active({impact})· {buckets}. 重启 PoE2 / Restart PoE2.");
            }
            else
            {
                var reason = plan.Missing.Count > 0 && plan.Missing.Count * 2 >= attempted
                    ? "规则包与当前 index 不匹配(游戏已更新?):先“还原”,再“生成规则包” / the rule pack is stale vs the current index — restore, then rebuild rules"
                    : plan.SkippedExperimental.Count == attempted
                        ? "所选类别全是置空类资源:把「风险档」调到 fx(特效)或 material(材质)后重试 / every matched rule blanks a resource — raise the risk tier to fx (effects) or material and retry"
                        : plan.Ignored.Count == attempted
                            ? plan.WhitelistIgnoredCount > 0
                                ? "全部被忽略列表或 shader 白名单剔除拦截 / everything was blocked by the ignore list or the shader whitelist"
                                : "全部被忽略列表拦截 / everything was blocked by the ignore list"
                            : plan.Unchanged.Count == attempted
                                ? "命中的文件与替换内容完全相同,无字节变化 / every matched file already contains the replacement — nothing to change"
                                : "勾选的类别没有命中任何文件 / the selection matched no files";
                AppendLog($"应用后 0 个文件变更。原因:{reason}");
                SetStatus($"⚠ 没有生效:{reason}。未写入任何文件,游戏不会变化 / nothing applied, nothing written.", warn: true);
            }
        }
        catch (Exception ex)
        {
            if (IsAccessDenied(ex))
            {
                ShowElevationHint();
            }
            else
            {
                StatusText.Text = $"应用失败 / Apply failed: {ex.Message}";
            }

            LogFailure("应用屏蔽", ex);
        }
        finally
        {
            // Every material-tier write needs its own confirmation: arming once must not cover the
            // next apply either, or the panel degrades into another click-through warning.
            _materialConfirmed = false;
            SetBusy(false, null);
            RefreshStatus();
        }
    }

    private async void OnRestore(object? sender, RoutedEventArgs e)
    {
        if (_game == null)
        {
            StatusText.Text = "请先检测游戏。 / Detect the game first.";
            return;
        }

        if (!_restoreArmed)
        {
            _restoreArmed = true;
            RestoreButton.Content = "再次点击确认 / Click again";
            StatusText.Text = "再次点击“还原”以确认。 / Click Restore again to confirm.";
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                _restoreArmed = false;
                RestoreButton.Content = "还原 / Restore";
            };
            timer.Start();
            return;
        }

        _restoreArmed = false;
        RestoreButton.Content = "还原 / Restore";
        SetBusy(true, "还原中… / Restoring…");
        try
        {
            var scope = (RestoreScopeBox.SelectedItem as RestoreScopeItem)?.Tiers;
            var result = await Task.Run(() => _service.Restore(
                new RestoreRequest { Game = _game, UndoTiers = scope }));
            if (result.Scoped)
                AppendLog($"按档位还原:撤销 {result.FilesRestored} 个,保留 {result.FilesKept} 个仍生效的屏蔽 / " +
                          $"scoped restore: {result.FilesRestored} undone, {result.FilesKept} still suppressed.");
            AppendLog(result.Message);
            StatusText.Text = result.RestoredIndex || result.PerFile || result.CleanedCustomBundles
                ? "还原完成 / Restored."
                : result.Message;
        }
        catch (Exception ex)
        {
            if (IsAccessDenied(ex))
            {
                ShowElevationHint();
            }
            else
            {
                StatusText.Text = $"还原失败 / Restore failed: {ex.Message}";
            }

            LogFailure("还原", ex);
        }
        finally
        {
            SetBusy(false, null);
            RefreshStatus();
        }
    }

    private void OnPresetChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_loading)
            return;
        RefreshCategories();
        SaveSettings();
    }

    private void OnCategorySearchChanged(object? sender, TextChangedEventArgs e)
    {
        RefreshVisibleGroups();
    }

    private void OnGroupFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        RefreshVisibleGroups();
    }

    private void OnClearSearch(object? sender, RoutedEventArgs e)
    {
        CategorySearchBox.Text = "";
        GroupFilterBox.SelectedIndex = 0;
        RefreshVisibleGroups();
    }

    private void OnGroupCheckBoxClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: CategoryGroupRow group } check)
        {
            group.SetSelection(check.IsChecked == true);
            UpdateSelectionText();
        }
    }

    private void OnSelectAll(object? sender, RoutedEventArgs e)
    {
        foreach (var row in _rows)
            row.IsSelected = true;
    }

    private void OnClearAll(object? sender, RoutedEventArgs e)
    {
        foreach (var row in _rows)
            row.IsSelected = false;
    }

    private void OnSaveIgnore(object? sender, RoutedEventArgs e)
    {
        _ignore = IgnoreList.FromLines((IgnoreBox.Text ?? "").Split('\n'));
        _ignore.Save(_paths.DefaultIgnorePath);
        StatusText.Text = "忽略列表已保存 / Ignore list saved.";
        // The scan skips ignored paths (they compress or blank regardless of the whitelist), so
        // editing the list changes which rows deserve to exist.
        InvalidateShaderWhitelistScan();
        InvalidateTextureWhitelistScan();
    }

    private void OnReloadIgnore(object? sender, RoutedEventArgs e)
    {
        _ignore = File.Exists(_paths.DefaultIgnorePath)
            ? IgnoreList.Load(_paths.DefaultIgnorePath)
            : IgnoreList.Default();
        IgnoreBox.Text = string.Join(Environment.NewLine, _ignore.Prefixes);
        StatusText.Text = "忽略列表已重新载入 / Ignore list reloaded.";
        InvalidateShaderWhitelistScan();
        InvalidateTextureWhitelistScan();
    }

    private void OnResetIgnore(object? sender, RoutedEventArgs e)
    {
        _ignore = IgnoreList.Default();
        IgnoreBox.Text = string.Join(Environment.NewLine, _ignore.Prefixes);
        StatusText.Text = "已恢复默认忽略列表(自己加的行和注释会一并去掉,按「保存」才写进 ignore.txt)/ default ignore list restored — your own lines and comments go with it; press 保存 to write ignore.txt.";
        InvalidateShaderWhitelistScan();
        InvalidateTextureWhitelistScan();
    }

    private void RefreshProfiles()
    {
        ProfileList.ItemsSource = _profiles.List();
    }

    private void OnSaveProfile(object? sender, RoutedEventArgs e)
    {
        var name = ProfileNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ProfileStatus.Text = "请输入档案名称。 / Enter a profile name.";
            return;
        }

        _ignore = IgnoreList.FromLines((IgnoreBox.Text ?? "").Split('\n'));
        var profile = new Profile
        {
            Name = name,
            Preset = PresetId() ?? "safe",
            Categories = _rows.Where(r => r.IsSelected).Select(r => r.Id).ToList(),
            Ignore = _ignore.Prefixes.ToList()
        };
        profile.SetTier(CurrentTier);
        profile.SetWriteStrategy(CurrentWriteStrategy);
        profile.Compression = CurrentCompression;
        _profiles.Save(profile);
        RefreshProfiles();
        ProfileStatus.Text = $"已保存 / Saved: {name}";
    }

    private void OnLoadProfile(object? sender, RoutedEventArgs e)
    {
        var name = (ProfileList.SelectedItem as string) ?? ProfileNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ProfileStatus.Text = "请选择档案。 / Select a profile.";
            return;
        }

        var profile = _profiles.Load(name);
        if (profile == null)
        {
            ProfileStatus.Text = $"档案不存在 / Profile not found: {name}";
            return;
        }

        _loading = true;
        SelectPreset(profile.Preset);
        TierBox.SelectedItem = TierItem.For(profile.EffectiveTier());
        BlankStyleBox.SelectedItem = WriteStrategyItem.For(profile.EffectiveWriteStrategy());
        var compression = profile.EffectiveCompression();
        CompressTexCheck.IsChecked = compression.Texture;
        TexDownscaleCheck.IsChecked = compression.TextureDownscale;
        CompressShaderCheck.IsChecked = compression.Shader;
        MeshLodCheck.IsChecked = compression.MeshLod;
        MeshDecimateCheck.IsChecked = compression.MeshDecimate;
        DecimateSlider.Value = compression.ClampedStrength;
        // The profile carries the whitelist removals; rows (when already scanned) are re-seeded
        // from them, and an unscanned profile's removals still gate the plan.
        _shaderExcluded = compression.ShaderExcluded is { Count: > 0 } ? [.. compression.ShaderExcluded] : null;
        if (_shaderEntries != null)
            ShowShaderWhitelistEntries(_shaderEntries);
        _texExcluded = compression.TextureExcluded is { Count: > 0 } ? [.. compression.TextureExcluded] : null;
        if (_texCurrentEntries != null)
            SeedTextureRows(_texCurrentEntries, _texCurrentDownscale);
        UpdateCompressionUi();
        NormalizeCompressionTiers("载入档案 / profile load");
        IgnoreBox.Text = string.Join(Environment.NewLine, profile.Ignore);
        RefreshCategories();

        var selected = profile.Categories.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in _rows)
            row.IsSelected = selected.Contains(row.Id);

        _loading = false;
        ProfileNameBox.Text = profile.Name;
        ProfileStatus.Text = $"已载入 / Loaded: {profile.Name}";
    }

    private void OnDeleteProfile(object? sender, RoutedEventArgs e)
    {
        var name = (ProfileList.SelectedItem as string) ?? ProfileNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return;

        _profiles.Delete(name);
        RefreshProfiles();
        ProfileStatus.Text = $"已删除 / Deleted: {name}";
    }

    private void OnProfileSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (ProfileList.SelectedItem is string name)
            ProfileNameBox.Text = name;
    }

    private void OnLanguageChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_loading)
            return;
        _settings.Language = LanguageId() ?? "zh";
        SaveSettings();
        RefreshCategories();
        // 白名单行的主/副标签随语言互换(中文名 vs 磁盘原名),行模型在种入时定死,须重种一次。
        if (_shaderEntries != null)
            ShowShaderWhitelistEntries(_shaderEntries);
        if (_texCurrentEntries != null)
            RebuildTextureNodes();   // 组头的中文/原名主次随语言换
    }

    private void RefreshStatus()
    {
        if (_game == null)
        {
            StateText.Text = "未检测到游戏。 / No game detected.";
            PackText.Text = _pack == null ? "无规则包 / No rule pack" : PackSummary();
            ApplyButton.IsEnabled = false;
            RestoreButton.IsEnabled = false;
            return;
        }

        var status = _service.GetStatus(_game);
        var lines = new List<string>
        {
            $"游戏 / Game: {GetKindLabel(status.Game)} · {status.Game.TargetPath}",
            $"状态 / State: {(status.IsModified ? "已应用 / modified" : "原始 / original")}",
            $"游戏更新 / Game updated: {(status.GameUpdated ? "是 / yes" : "否 / no")}",
            $"自定义 bundle / Custom bundles: {(status.CustomBundlesExist ? "存在 / present" : "无 / none")}",
            $"备份 / Backup: {(status.State?.BackupPath ?? "无 / none")}"
        };

        if (status.GameUpdated)
            lines.Add("警告：游戏已更新，旧备份不匹配。请先还原/清理，再重新生成规则包。 / " +
                      "Warning: game updated. Restore/clean, then rebuild rules.");

        if (status.State != null)
            lines.Add($"已应用 / Applied: {status.State.FileCount} files · {status.State.Preset} · {status.State.AppliedAt:yyyy-MM-dd HH:mm}");

        StateText.Text = string.Join(Environment.NewLine, lines);
        PackText.Text = PackSummary();
        ApplyButton.IsEnabled = _pack != null && _rows.Any(r => r.IsSelected);
        RestoreButton.IsEnabled = status.State != null || status.CustomBundlesExist;
        UpdateOrphanBundlePanel(status);
    }

    /// <summary>
    /// The dead end has two halves, and the status line only shows one of them: bundles present,
    /// no state. 应用 refuses and 还原 has no backup path, so the panel is the only way out that
    /// does not require a terminal. Cheap to decide — it is exactly what status already knows.
    /// </summary>
    private void UpdateOrphanBundlePanel(StatusResult status)
    {
        var orphan = status.CustomBundlesExist && status.State == null;
        OrphanBundlePanel.IsVisible = orphan;
        if (!orphan)
        {
            OrphanCleanResult.Text = "";
            return;
        }

        var files = _service.ListCustomBundleFiles(status.Game);
        // The file names go on the header line, never on the result line: that one belongs to the
        // cleanup, and overwriting it here would erase "I kept these because the index still
        // references them" the moment the status refresh finishes — the exact sentence the user
        // needs after clicking.
        OrphanBundleText.Text = $"发现 {files.Count} 个遗留自定义 bundle,但没有状态文件" +
                                (files.Count > 0 ? $"({string.Join(" · ", files.Select(System.IO.Path.GetFileName).Take(3))})" : "") +
                                $" / {files.Count} leftover custom bundle file(s), no state file";
    }

    private async void OnDiscardOrphanBundles(object? sender, RoutedEventArgs e)
    {
        if (_game == null)
            return;

        // The scan that decides what is safe to delete reads every index record — a minute-scale job
        // on a live client, so it runs off the UI thread behind the busy banner like apply does.
        SetBusy(true, "检查 index 里的引用… / checking index references");
        try
        {
            var result = await Task.Run(() => _service.DiscardOrphanCustomBundles(_game));
            if (result.StateExists)
            {
                OrphanCleanResult.Text = "有状态文件,这里不动 —— 请用「还原」/ a state file exists: use Restore";
            }
            else if (result.Remaining.Count == 0)
            {
                OrphanCleanResult.Text = $"已清理 {result.Removed} 个,现在可以「生成规则包 → 应用」 / " +
                                         $"{result.Removed} removed — build rules and Apply again";
                AppendLog($"清理遗留自定义 bundle:{result.Removed} 个 / discarded {result.Removed} leftover custom bundle(s)");
            }
            else
            {
                OrphanCleanResult.Text = $"删了 {result.Removed} 个,但仍有 {result.Remaining.Count} 个被 index 引用," +
                                         "说明客户端里还有生效的补丁 / removed " +
                                         $"{result.Removed}, but {result.Remaining.Count} are still referenced — " +
                                         "the client still has a live patch";
            }

            RefreshStatus();
        }
        catch (Exception ex)
        {
            SetStatus($"清理失败 / cleanup failed: {ex.Message}", warn: true);
            AppendLog($"清理遗留 bundle 失败,原始异常如下 / cleanup failed, raw exception follows: {ex}");
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private string PackSummary()
    {
        if (_pack == null)
            return "无规则包 / No rule pack";

        // Per tier, because one "experimental" number made a 50k-rule .mat class look identical
        // to a 2.5k-rule .fxgraph class.
        var fx = _pack.Categories.Sum(c => c.Rules.Count(r => r.Tier == RiskTier.Fx));
        var material = _pack.Categories.Sum(c => c.Rules.Count(r => r.Tier == RiskTier.Material));
        return $"规则包 / Pack: {_pack.Name} · {_pack.RuleCount} rules · " +
               $"{_pack.Categories.Count} categories · 特效 {fx} · 材质 {material} / " +
               $"{fx} fx · {material} material";
    }

    private void SetStatus(string text, bool warn = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = Brush.Parse(warn ? "#E5A64A" : "#AAB2C0");
    }

    private void SetBusy(bool busy, string? message)
    {
        DetectButton.IsEnabled = !busy;
        RefreshButton.IsEnabled = !busy;
        BuildPackButton.IsEnabled = !busy;
        ApplyButton.IsEnabled = !busy && _game != null && _pack != null && _rows.Any(r => r.IsSelected);
        RestoreButton.IsEnabled = !busy && _game != null;
        OrphanCleanButton.IsEnabled = !busy;
        if (message != null)
            StatusText.Text = message;
    }

    private void AppendLog(string message)
    {
        AppLog.Info(_paths, message);
        var line = $"{DateTime.Now:HH:mm:ss} {message}";
        LogBox.Text = string.IsNullOrEmpty(LogBox.Text) ? line : LogBox.Text + Environment.NewLine + line;
        LogBox.CaretIndex = LogBox.Text?.Length ?? 0;
    }

    /// <summary>Clears the on-screen log only. Every line was written to logs/app.log the moment
    /// it appeared, so the file keeps the evidence — the button tidies the view, never the record.
    /// The tidy-up itself goes to the file, which is why the box stays empty.</summary>
    private void OnClearLog(object? sender, RoutedEventArgs e)
    {
        LogBox.Clear();
        AppLog.Info(_paths, "日志显示已清空,文件日志保留 / log display cleared; the file log is kept");
    }

    /// <summary>The tier the user is currently armed with. Never null-safe-by-accident: an
    /// uninitialised ComboBox (no selection yet) means the safest tier, not "include everything".</summary>
    /// <summary>
    /// Log an exception with a Chinese frame naming the step that failed, then the raw dump. The
    /// stack stays untranslated on purpose — it is what gets pasted into an issue, and a localised
    /// paraphrase of it would only make the two disagree.
    /// </summary>
    private void LogFailure(string step, Exception ex)
    {
        AppendLog($"{step}时出错,以下为原始异常信息 / error during {step}; raw exception follows:");
        AppendLog(ex.ToString());
    }

    private RiskTier CurrentTier => (TierBox.SelectedItem as TierItem)?.Tier ?? RiskTier.Safe;

    /// <summary>
    /// The preset token (`safe`/`clean`/…). Read from the item when there is one and from a bare
    /// string otherwise: profiles and the headless tests hand back the token directly, and a preset
    /// that silently resolves to "safe" because of a cast would change what gets suppressed.
    /// </summary>
    private string? PresetId() => PresetBox.SelectedItem switch
    {
        PresetItem item => item.Id,
        string raw => raw,
        _ => null
    };

    private string? LanguageId() => LanguageBox.SelectedItem switch
    {
        LanguageItem item => item.Id,
        string raw => raw,
        _ => null
    };

    private void SelectPreset(string? id) =>
        PresetBox.SelectedItem = (PresetBox.ItemsSource as PresetItem[])?.FirstOrDefault(i => i.Id == id);

    private void SelectLanguage(string? id) =>
        LanguageBox.SelectedItem = (LanguageBox.ItemsSource as LanguageItem[])?.FirstOrDefault(i => i.Id == id);

    /// <summary>The write strategy the user is currently armed with. Anything unrecognised means
    /// template, never zero bytes or compression: a half-initialised combo box must not silently
    /// downgrade the client or start compressing.</summary>
    private WriteStrategy CurrentWriteStrategy =>
        (BlankStyleBox.SelectedItem as WriteStrategyItem)?.Strategy ?? WriteStrategy.Template;

    /// <summary>What a blanking strategy writes, derived from the current write strategy.</summary>
    private BlankStyle CurrentBlankStyle => WriteStrategies.ToBlankStyle(CurrentWriteStrategy);

    private static readonly (string Key, string Zh, string ZhShort, string En)[] ImpactLabels =
    [
        (ImpactBreakdown.Shader, "shader 精简", "shader", "graphs simplified"),
        (ImpactBreakdown.TexSameRes, "贴图·同分辨率", "贴图同分", "textures same-res"),
        (ImpactBreakdown.TexDownscale, "贴图·降分辨率", "贴图降分", "textures downscaled"),
        (ImpactBreakdown.MeshLod, "网格 LOD", "网格LOD", "mesh LOD swap"),
        (ImpactBreakdown.MeshDecimate, "网格减面", "减面", "mesh decimation"),
        (ImpactBreakdown.BlankTemplate, "置空·合法空资源", "空资源", "blanks → valid empty resource"),
        (ImpactBreakdown.BlankEmpty, "置空·0 字节", "0字节", "blanks → 0 bytes"),
        (ImpactBreakdown.Other, "其它(脚本手术/透明贴图)", "其它", "other (.ao surgery, transparent dds)")
    ];

    /// <summary>
    /// One line per non-empty impact kind ("· shader 精简 / graphs simplified: 367"), or a compact
    /// one-liner for the status bar ("shader 367 · 空资源 15567"). Texture modes are mutually
    /// exclusive per apply (one DdsCodec branch), so a file can never land in both texture rows.
    /// </summary>
    internal static string ImpactDetail(PatchPlan plan, CompressionOptions options, BlankStyle style, bool shortForm)
    {
        var rows = ImpactBreakdown.Of(plan, options, style)
            .Where(r => r.Count > 0)
            .ToList();
        var sep = shortForm ? " · " : "\n";
        return string.Join(sep, rows.Select(r =>
        {
            var l = ImpactLabels.First(x => x.Key == r.Key);
            return shortForm ? $"{l.ZhShort} {r.Count}" : $"· {l.Zh} / {l.En}:{r.Count}";
        }));
    }

    /// <summary>Compression is opt-in per class: an uninitialised check box means off, never on.</summary>
    private CompressionOptions CurrentCompression => new()
    {
        Texture = CompressTexCheck.IsChecked == true,
        TextureDownscale = TexDownscaleCheck.IsChecked == true,
        Shader = CompressShaderCheck.IsChecked == true,
        // A copy: settings/profiles must not alias the live field the row handlers mutate.
        ShaderExcluded = _shaderExcluded is { Count: > 0 } ? [.. _shaderExcluded] : null,
        TextureExcluded = _texExcluded is { Count: > 0 } ? [.. _texExcluded] : null,
        MeshLod = MeshLodCheck.IsChecked == true,
        MeshDecimate = MeshDecimateCheck.IsChecked == true,
        DecimateStrength = (int)DecimateSlider.Value
    };

    // ------------------------------------------------------------------
    // shader 白名单(默认全勾;折叠;取消勾选 = 该图完全不处理)
    // ------------------------------------------------------------------

    /// <summary>
    /// Fold/unfold the whitelist with its master box and kick the first scan. Ticking the box
    /// 列出 the list — but folded by default, because the accepted set is in the hundreds and the
    /// point of the box itself was never to browse them.
    /// </summary>
    private void UpdateShaderWhitelistVisibility()
    {
        var show = CompressionPanel.IsVisible &&
                   CompressShaderCheck.IsEnabled && CompressShaderCheck.IsChecked == true;
        ShaderWhitelistBox.IsVisible = show;
        if (!show)
            ShaderWhitelistBox.IsExpanded = false; // re-appearing starts folded again (默认折叠)
        UpdateShaderWhitelistUi();
        if (show && !_loading)
            EnsureShaderWhitelistScan();
    }

    private void EnsureShaderWhitelistScan()
    {
        if (!ShaderWhitelistBox.IsVisible || _shaderEntries != null || _shaderScanning)
            return;
        if (_game == null)
            return; // the status line already says 未扫描; nothing to read yet
        _ = ScanShaderWhitelistAsync();
    }

    private async Task ScanShaderWhitelistAsync()
    {
        if (_shaderScanning || _game == null)
            return;
        _shaderScanning = true;
        _shaderScanError = null;
        UpdateShaderWhitelistUi();
        try
        {
            var game = _game;
            // The ignore list as currently typed: it gates the same candidates in the plan, so the
            // listed rows match what the next 应用 would touch.
            var ignore = IgnoreList.FromLines((IgnoreBox.Text ?? "").Split('\n'));
            var entries = await Task.Run(() => _service.ListSimplifiableShaders(game, ignore));
            ShowShaderWhitelistEntries(entries);
            AppendLog($"shader 白名单:本机谓词命中 {entries.Count} 个 .fxgraph / {entries.Count} graphs accepted on this client");
        }
        catch (Exception ex)
        {
            _shaderScanError = ex.Message;
            LogFailure("shader 白名单扫描", ex);
        }
        finally
        {
            _shaderScanning = false;
            UpdateShaderWhitelistUi();
        }
    }

    /// <summary>
    /// Feed the list. Also the seam the headless GUI test and gui-shot call instead of opening a
    /// client index — the scan is the only part of the whitelist that needs the game.
    /// </summary>
    private void ShowShaderWhitelistEntries(IReadOnlyList<CompressionPlanner.ShaderWhitelistEntry> entries)
    {
        _shaderEntries = [.. entries];
        _shaderScanError = null;
        var excluded = new HashSet<string>(_shaderExcluded ?? [], StringComparer.OrdinalIgnoreCase);
        var english = IsEnglishFirst();
        _shaderRows.Clear();
        foreach (var entry in _shaderEntries)
        {
            // 繁體名逐字来自实测表(ShaderNames);查无此名就退回磁盘原名——宁可少译,不可造名。
            var known = ShaderNames.TryGet(entry.Path, out var named);
            var row = new ShaderWhiteRow
            {
                Path = entry.Path,
                OriginalBytes = entry.OriginalBytes,
                SimplifiedBytes = entry.SimplifiedBytes,
                ZhName = known ? named.Zh : "",
                NameSource = known ? named.Source : "",
                EnglishFirst = english,
                // 默认全勾:an unscanned/never-touched graph compresses exactly as before this
                // feature; a row only appears unchecked if the user (or a profile) removed it.
                IsSelected = !excluded.Contains(entry.Path)
            };
            row.PropertyChanged += (_, _) =>
            {
                if (!_shaderRowBulk)
                    CommitShaderWhitelist();
            };
            _shaderRows.Add(row);
        }
        // Commit no longer rebuilds the node tree (that would fight the user's open groups), so the
        // fresh rows need their buckets/groups built here first.
        RebuildShaderNodes();
        CommitShaderWhitelist();
    }

    private bool IsEnglishFirst() =>
        string.Equals(LanguageId(), "en", StringComparison.OrdinalIgnoreCase);

    /// <summary>Rebuild the persisted exclusions from the rows: unchecked paths plus everything
    /// previously excluded that this scan did not list (a client update can drop or restore a
    /// graph; the user's "never touch this one" must not silently evaporate).</summary>
    private void CommitShaderWhitelist()
    {
        if (_shaderEntries != null)
        {
            var next = _shaderRows.Where(r => !r.IsSelected).Select(r => r.Path).ToList();
            if (_shaderExcluded != null)
            {
                var listed = new HashSet<string>(_shaderRows.Select(r => r.Path), StringComparer.OrdinalIgnoreCase);
                next.AddRange(_shaderExcluded.Where(p => !listed.Contains(p)));
            }
            _shaderExcluded = next.Count > 0 ? next : null;
        }
        // 勾选不重建节点树(会弹回用户展开的组),但要把各级三态刷新到位。
        foreach (var bucket in _shaderBuckets)
        {
            foreach (var group in bucket.Groups)
                group.UpdateSelectionState();
            bucket.UpdateSelectionState();
        }
        UpdateShaderWhitelistUi();
        if (_loading)
            return;
        // Changing the whitelist invalidates a pending confirmation just like the boxes do.
        _materialConfirmed = false;
        MaterialConfirmPanel.IsVisible = false;
        SaveSettings();
    }

    private sealed class ShaderGroupAcc
    {
        public string Display = "";
        public string Sub = "";
        public readonly List<ShaderWhiteRow> Rows = [];
    }

    /// <summary>两级重建:用途桶 → 目录组(与贴图白名单同构,见 <see cref="ShaderTaxonomy"/>)。
    /// 搜索命中自动全展开(否则命中行藏在折叠组里,搜索成了摆设);平时记住用户手动展开过的
    /// 桶/组;桶内 &lt;<see cref="WhiteSmallGroupFloor"/> 文件的小目录满 2 个才并进「其他小目录」。</summary>
    private void RebuildShaderNodes()
    {
        var query = (ShaderWhiteSearchBox?.Text ?? "").Trim().ToLowerInvariant();
        var searching = query.Length > 0;
        var bucketLabel = new Dictionary<string, string>(StringComparer.Ordinal);
        var byBucket = new Dictionary<string, Dictionary<string, ShaderGroupAcc>>(StringComparer.Ordinal);
        foreach (var row in _shaderRows)
        {
            if (!ShaderTaxonomy.TryClassify(row.Path, out var bk, out var bz, out var grp))
                continue;
            bucketLabel[bk] = bz;
            if (!byBucket.TryGetValue(bk, out var gs)) gs = byBucket[bk] = [];
            if (!gs.TryGetValue(grp.Key, out var g))
            {
                gs[grp.Key] = g = new ShaderGroupAcc
                {
                    Display = grp.RawLeaf,
                    // 组键带层级时(masks 在 general 下)把完整键放进副标,免得同名末段互相混淆。
                    Sub = grp.Key.Contains('/') && grp.Key != "(root)" ? grp.Key : ""
                };
            }
            g.Rows.Add(row);
        }

        _shaderBuckets.Clear();
        foreach (var (bk, gs) in byBucket)
        {
            var shown = new List<(string Key, ShaderGroupAcc G, List<ShaderWhiteRow> Rows)>();
            var tail = new List<(string Key, ShaderGroupAcc G, List<ShaderWhiteRow> Rows)>();
            foreach (var kv in gs)
            {
                var rows = new List<ShaderWhiteRow>();
                foreach (var r in kv.Value.Rows)
                    if (!searching || r.SearchText.Contains(query))
                        rows.Add(r);
                if (rows.Count == 0) continue;
                // 搜索时长尾不合并:命中行不该藏进「小目录」。
                if (searching || rows.Count >= WhiteSmallGroupFloor) shown.Add((kv.Key, kv.Value, rows));
                else tail.Add((kv.Key, kv.Value, rows));
            }
            var merged = new List<ShaderWhiteRow>();
            if (tail.Count >= 2)
            {
                var acc = new ShaderGroupAcc { Display = "其他小目录", Sub = $"{tail.Count} 个目录" };
                foreach (var t in tail.OrderBy(x => x.Key, StringComparer.Ordinal)) merged.AddRange(t.Rows);
                acc.Rows.AddRange(merged);
                shown.Add(("__tail__", acc, acc.Rows));
            }
            else shown.AddRange(tail);
            if (shown.Count == 0) continue;

            var bucketNode = new ShaderWhiteBucketNode
            {
                Key = bk,
                Label = bucketLabel[bk],
                FileCount = shown.Sum(x => x.Rows.Count),
                IsExpanded = searching || _shaderBucketsExpanded.Contains(bk)
            };
            bucketNode.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ShaderWhiteBucketNode.IsExpanded))
                    TrackExpand(_shaderBucketsExpanded, bk, bucketNode.IsExpanded);
            };
            foreach (var g in shown.OrderByDescending(x => x.Rows.Count))
            {
                var gkey = $"{bk}/{g.Key}";
                var groupNode = new ShaderWhiteGroupNode
                {
                    Key = g.Key,
                    Display = g.G.Display,
                    Sublabel = g.G.Sub,
                    IsExpanded = searching || _shaderGroupsExpanded.Contains(gkey)
                };
                groupNode.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(ShaderWhiteGroupNode.IsExpanded))
                        TrackExpand(_shaderGroupsExpanded, gkey, groupNode.IsExpanded);
                };
                foreach (var row in g.Rows)
                    groupNode.Rows.Add(row);
                groupNode.UpdateSelectionState();
                bucketNode.Groups.Add(groupNode);
            }
            bucketNode.UpdateSelectionState();
            _shaderBuckets.Add(bucketNode);
        }
        // 桶按文件数从多到少;「其他特效」垫底。
        var ordered = _shaderBuckets.OrderByDescending(b => b.Key == "misc" ? -1 : b.FileCount).ToList();
        _shaderBuckets.Clear();
        foreach (var b in ordered) _shaderBuckets.Add(b);
    }

    private readonly HashSet<string> _shaderGroupsExpanded = [];

    private void OnShaderWhiteBucketClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: ShaderWhiteBucketNode bucket } check)
        {
            _shaderRowBulk = true;
            bucket.SetSelection(check.IsChecked == true);
            _shaderRowBulk = false;
            CommitShaderWhitelist();
        }
    }

    private void OnShaderWhiteGroupClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: ShaderWhiteGroupNode group } check)
        {
            _shaderRowBulk = true;
            group.SetSelection(check.IsChecked == true);
            _shaderRowBulk = false;
            CommitShaderWhitelist();
        }
    }

    private void UpdateShaderWhitelistUi()
    {
        var ticked = _shaderRows.Count(r => r.IsSelected);
        var total = _shaderRows.Count;
        var excludedCount = _shaderExcluded?.Count ?? 0;
        var untickedRows = _shaderRows.Count(r => !r.IsSelected);
        var stale = Math.Max(0, excludedCount - untickedRows);
        ShaderWhitelistSummary.Text = _shaderScanning
            ? "扫描中… / scanning…"
            : _shaderScanError != null
                ? "扫描失败 / scan failed"
                : total > 0
                    ? $"已勾 {ticked}/{total} / {ticked}/{total} ticked" +
                      (stale > 0 ? $",另保留旧剔除 {stale} / {stale} carried over" : "")
                    : excludedCount > 0
                        ? $"未扫描 · 已剔除 {excludedCount} / not scanned, {excludedCount} excluded"
                        : "展开前自动扫描本机 / scans on tick";
        ShaderWhitelistStatus.Text = _shaderScanning
            ? "读取 shader 根目录的 .fxgraph… / reading the shader roots…"
            : _shaderScanError != null
                ? $"扫描失败:{_shaderScanError} / scan failed"
                : total == 0 && _shaderEntries != null
                    ? "本机谓词没有命中任何 .fxgraph / nothing accepted on this client"
                    : "";
    }

    private void InvalidateShaderWhitelistScan()
    {
        _shaderEntries = null;
        _shaderScanError = null;
        _shaderRows.Clear();
        _shaderBuckets.Clear();
        _shaderBucketsExpanded.Clear();
        _shaderGroupsExpanded.Clear();
        UpdateShaderWhitelistUi();
        EnsureShaderWhitelistScan();
    }

    private void OnShaderWhiteSearchChanged(object? sender, Avalonia.Controls.TextChangedEventArgs e)
        => RebuildShaderNodes();

    private void OnShaderWhiteTickAll(object? sender, RoutedEventArgs e)
    {
        _shaderRowBulk = true;
        foreach (var row in _shaderRows)
            row.IsSelected = true;
        _shaderRowBulk = false;
        // "全部勾回" means unrestricted: stale carried-over entries go with it, or an old client's
        // list would keep quietly excluding graphs the player can no longer even see unticked.
        _shaderExcluded = null;
        CommitShaderWhitelist();
    }

    private void OnShaderWhiteUntickAll(object? sender, RoutedEventArgs e)
    {
        if (_shaderEntries == null)
            return;
        _shaderRowBulk = true;
        foreach (var row in _shaderRows)
            row.IsSelected = false;
        _shaderRowBulk = false;
        CommitShaderWhitelist();
    }

    private async void OnShaderWhiteRescan(object? sender, RoutedEventArgs e)
    {
        _shaderEntries = null;
        _shaderRows.Clear();
        _shaderBuckets.Clear();
        _shaderBucketsExpanded.Clear();
        _shaderGroupsExpanded.Clear();
        UpdateShaderWhitelistUi();
        await ScanShaderWhitelistAsync();
    }

    // ------------------------------------------------------------------
    // 贴图白名单(两级:用途桶→目录组;默认全勾;折叠;取消 = 这张图两模式都完全不碰)
    // ------------------------------------------------------------------

    private void UpdateTextureWhitelistVisibility()
    {
        var show = CompressionPanel.IsVisible &&
                   CompressTexCheck.IsEnabled && CompressTexCheck.IsChecked == true;
        TextureWhitelistBox.IsVisible = show;
        if (!show)
            TextureWhitelistBox.IsExpanded = false;
        UpdateTextureWhitelistUi();
        if (!show || _loading)
            return;
        var down = TexDownscaleCheck.IsChecked == true;
        // Mode switch swaps the accepted set (smooth alpha joins under downscale), so show the cache
        // for the active mode; scan on first view of a mode we haven't computed yet.
        if (_texEntriesByMode.TryGetValue(down, out var cached))
        {
            if (_texCurrentEntries == null || down != _texCurrentDownscale)
                SeedTextureRows(cached, down);
            return;
        }
        EnsureTextureScan();
    }

    private void EnsureTextureScan()
    {
        if (!TextureWhitelistBox.IsVisible || _texScanning)
            return;
        if (_game == null || _texEntriesByMode.ContainsKey(TexDownscaleCheck.IsChecked == true))
            return;
        _ = ScanTextureWhitelistAsync();
    }

    private async Task ScanTextureWhitelistAsync()
    {
        if (_texScanning || _game == null)
            return;
        _texScanning = true;
        _texScanError = null;
        UpdateTextureWhitelistUi();
        try
        {
            var game = _game;
            var ignore = IgnoreList.FromLines((IgnoreBox.Text ?? "").Split('\n'));
            var down = TexDownscaleCheck.IsChecked == true;
            var entries = await Task.Run(() => _service.ListCompressibleTextures(game, ignore, down));
            _texEntriesByMode[down] = entries;
            SeedTextureRows(entries, down);
            AppendLog($"贴图白名单:本机 {entries.Count} 张可压缩{(down ? "(降分辨率)" : "(同分辨率)")} / {entries.Count} textures compressible ({(down ? "downscale" : "same-res")})");
        }
        catch (Exception ex)
        {
            _texScanError = ex.Message;
            LogFailure("贴图白名单扫描", ex);
        }
        finally
        {
            _texScanning = false;
            UpdateTextureWhitelistUi();
        }
    }

    /// <summary>Seam for the headless GUI test and gui-shot (and the mode-cache reseed): feed entries
    /// without opening an index. Selection comes from _texExcluded, so a profile/old-save exclusion
    /// applies before any scan too.</summary>
    private void SeedTextureRows(IReadOnlyList<CompressionPlanner.TextureWhitelistEntry> entries, bool downscale)
    {
        _texCurrentEntries = [.. entries];
        _texCurrentDownscale = downscale;
        _texScanError = null;
        var excluded = new HashSet<string>(_texExcluded ?? [], StringComparer.OrdinalIgnoreCase);
        _texSelected.Clear();
        foreach (var e in entries)
            _texSelected[e.Path] = !excluded.Contains(e.Path);   // 默认全勾
        RebuildTextureNodes();
        CommitTextureWhitelist();
    }

    private sealed class TexGroupAcc
    {
        public string Display = "";
        public string Sub = "";
        public bool Match;
        public readonly List<CompressionPlanner.TextureWhitelistEntry> Rows = [];
    }

    private void RebuildTextureNodes()
    {
        var query = (TextureWhiteSearchBox?.Text ?? "").Trim().ToLowerInvariant();
        _texBuckets.Clear();
        if (_texCurrentEntries == null)
            return;
        var searching = query.Length > 0;

        // 累加器:桶 key → (中文桶名, 组 key → 组累加)。
        var bucketLabel = new Dictionary<string, string>(StringComparer.Ordinal);
        var byBucket = new Dictionary<string, Dictionary<string, TexGroupAcc>>(StringComparer.Ordinal);
        foreach (var entry in _texCurrentEntries)
        {
            if (!TextureTaxonomy.TryClassify(entry.Path, out var bk, out var bz, out var grp))
                continue;
            bucketLabel[bk] = bz;
            if (!byBucket.TryGetValue(bk, out var gs)) gs = byBucket[bk] = [];
            if (!gs.TryGetValue(grp.Key, out var g))
            {
                var official = TextureTaxonomy.OfficialName(grp.Key);
                g = new TexGroupAcc { Display = official ?? grp.RawLeaf, Sub = official != null ? grp.RawLeaf : "" };
                gs[grp.Key] = g;
            }
            g.Rows.Add(entry);
            if (!g.Match && (!searching || entry.Path.ToLowerInvariant().Contains(query) ||
                             (TextureTaxonomy.OfficialName(grp.Key)?.ToLowerInvariant().Contains(query) ?? false)))
                g.Match = true;
        }

        foreach (var (bk, gs) in byBucket)
        {
            var shown = new List<(string Key, TexGroupAcc G)>();
            var tail = new List<(string Key, TexGroupAcc G)>();
            foreach (var kv in gs)
            {
                if (!kv.Value.Match) continue;
                // 搜索时长尾不合并(命中行不该藏进「小目录」);平时按阈值合并,防数百小组淹没列表。
                if (searching || kv.Value.Rows.Count >= WhiteSmallGroupFloor) shown.Add((kv.Key, kv.Value));
                else tail.Add((kv.Key, kv.Value));
            }
            // 只有凑够 2 个小组才值得合并成「其他小目录」;单个小组保留真名(否则根目录那种只有一组的
            // 桶会被自己的名字盖掉,也丢了可搜索性)。
            if (tail.Count >= 2)
            {
                var merged = new TexGroupAcc { Display = "其他小目录", Sub = $"{tail.Count} 个目录" };
                foreach (var t in tail.OrderBy(x => x.Key, StringComparer.Ordinal)) merged.Rows.AddRange(t.G.Rows);
                shown.Add(("__tail__", merged));
            }
            else
                shown.AddRange(tail);
            if (shown.Count == 0) continue;

            var bucketNode = new TextureBucketNode
            {
                Key = bk,
                Label = bucketLabel[bk],
                FileCount = shown.Sum(x => x.G.Rows.Count),
                IsExpanded = searching || _texBucketsExpanded.Contains(bk)
            };
            bucketNode.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TextureBucketNode.IsExpanded))
                    TrackExpand(_texBucketsExpanded, bucketNode.Key, bucketNode.IsExpanded);
            };
            foreach (var g in shown.OrderByDescending(x => x.G.Rows.Count))
            {
                var gkey = $"{bk}/{g.Key}";
                var groupNode = new TextureGroupNode
                {
                    Key = g.Key,
                    Display = g.G.Display,
                    Sublabel = g.G.Sub,
                    IsExpanded = searching || _texGroupsExpanded.Contains(gkey)
                };
                groupNode.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(TextureGroupNode.IsExpanded))
                        TrackExpand(_texGroupsExpanded, gkey, groupNode.IsExpanded);
                };
                foreach (var row in g.G.Rows)
                {
                    var rn = new TextureWhiteRow
                    {
                        Path = row.Path, OriginalBytes = row.OriginalBytes, CompressedBytes = row.CompressedBytes,
                        IsSelected = _texSelected.TryGetValue(row.Path, out var sel) ? sel : true
                    };
                    rn.PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(TextureWhiteRow.IsSelected))
                        {
                            _texSelected[rn.Path] = rn.IsSelected;
                            if (!_texBulk) CommitTextureWhitelist();
                        }
                    };
                    groupNode.Rows.Add(rn);
                }
                groupNode.UpdateSelectionState();
                bucketNode.Groups.Add(groupNode);
            }
            bucketNode.UpdateSelectionState();
            _texBuckets.Add(bucketNode);
        }
        // 桶按文件数从多到少,技能与战斗一般最大;根目录散图放最后。
        var ordered = _texBuckets.OrderByDescending(b => b.Key == "root" ? -1 : b.FileCount).ToList();
        _texBuckets.Clear();
        foreach (var b in ordered) _texBuckets.Add(b);
    }

    private static void TrackExpand(HashSet<string> set, string key, bool expanded)
    {
        if (expanded) set.Add(key); else set.Remove(key);
    }

    /// <summary>Recompute _texExcluded from the live selection map. Kept separate from rebuild so
    /// ticking never re-creates the node tree (that would fight the user's open buckets). A path is
    /// excluded when its _texSelected is false, plus carried-over exclusions not in this scan.</summary>
    private void CommitTextureWhitelist()
    {
        if (_texCurrentEntries != null)
        {
            var next = _texCurrentEntries.Where(e => _texSelected.TryGetValue(e.Path, out var s) && !s)
                .Select(e => e.Path).ToList();
            if (_texExcluded != null)
            {
                var listed = new HashSet<string>(_texCurrentEntries.Select(e => e.Path), StringComparer.OrdinalIgnoreCase);
                next.AddRange(_texExcluded.Where(p => !listed.Contains(p)));
            }
            _texExcluded = next.Count > 0 ? next : null;
        }
        // 勾选不重建节点树(会弹回用户展开的组),但要把各级三态刷新到位。
        foreach (var bucket in _texBuckets)
        {
            foreach (var group in bucket.Groups)
                group.UpdateSelectionState();
            bucket.UpdateSelectionState();
        }
        UpdateTextureWhitelistUi();
        if (_loading)
            return;
        _materialConfirmed = false;
        MaterialConfirmPanel.IsVisible = false;
        SaveSettings();
    }

    private void UpdateTextureWhitelistUi()
    {
        var total = _texCurrentEntries?.Count ?? 0;
        var ticked = _texSelected.Values.Count(v => v);
        var excludedCount = _texExcluded?.Count ?? 0;
        var stale = Math.Max(0, excludedCount - (total - ticked));
        TextureWhitelistSummary.Text = _texScanning
            ? "扫描中… / scanning…"
            : _texScanError != null
                ? "扫描失败 / scan failed"
                : total > 0
                    ? $"已勾 {ticked}/{total} / {ticked}/{total} ticked" +
                      (stale > 0 ? $",另保留旧剔除 {stale} / {stale} carried" : "")
                    : excludedCount > 0
                        ? $"未扫描 · 已剔除 {excludedCount} / not scanned, {excludedCount} excluded"
                        : "展开前自动扫描本机 / scans on tick";
        TextureWhitelistStatus.Text = _texScanning
            ? "读取 art/particles 的 BC7 贴图… / reading particle textures…"
            : _texScanError != null
                ? $"扫描失败:{_texScanError} / scan failed"
                : total == 0 && _texCurrentEntries != null
                    ? "本机没有可压缩的 .dds / nothing compressible on this client"
                    : "";
    }

    private void InvalidateTextureWhitelistScan()
    {
        _texEntriesByMode.Clear();
        _texCurrentEntries = null;
        _texScanError = null;
        _texBuckets.Clear();
        _texBucketsExpanded.Clear();
        _texGroupsExpanded.Clear();
        UpdateTextureWhitelistUi();
        EnsureTextureScan();
    }

    private void OnTextureWhiteSearchChanged(object? sender, Avalonia.Controls.TextChangedEventArgs e)
        => RebuildTextureNodes();

    private void OnTextureBucketClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: TextureBucketNode bucket } check)
        {
            _texBulk = true;
            bucket.SetSelection(check.IsChecked == true);
            _texBulk = false;
            CommitTextureWhitelist();
        }
    }

    private void OnTextureGroupClick(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: TextureGroupNode group } check)
        {
            _texBulk = true;
            group.SetSelection(check.IsChecked == true);
            _texBulk = false;
            CommitTextureWhitelist();
        }
    }

    private void OnTextureWhiteTickAll(object? sender, RoutedEventArgs e)
    {
        _texBulk = true;
        foreach (var key in _texSelected.Keys.ToList())
            _texSelected[key] = true;
        foreach (var b in _texBuckets) foreach (var g in b.Groups) foreach (var r in g.Rows) r.IsSelected = true;
        _texBulk = false;
        _texExcluded = null;   // 全部勾回 = 连旧存档里表外剔除一起清掉
        CommitTextureWhitelist();
    }

    private void OnTextureWhiteUntickAll(object? sender, RoutedEventArgs e)
    {
        if (_texCurrentEntries == null)
            return;
        _texBulk = true;
        foreach (var key in _texSelected.Keys.ToList())
            _texSelected[key] = false;
        foreach (var b in _texBuckets) foreach (var g in b.Groups) foreach (var r in g.Rows) r.IsSelected = false;
        _texBulk = false;
        CommitTextureWhitelist();
    }

    private async void OnTextureWhiteRescan(object? sender, RoutedEventArgs e)
    {
        var down = TexDownscaleCheck.IsChecked == true;
        _texEntriesByMode.Remove(down);
        _texCurrentEntries = null;
        _texBuckets.Clear();
        _texBucketsExpanded.Clear();
        _texGroupsExpanded.Clear();
        UpdateTextureWhitelistUi();
        await ScanTextureWhitelistAsync();
    }

    private void UpdateCompressionUi()
    {
        // The compression toggles only appear when the chosen write strategy actually compresses.
        CompressionPanel.IsVisible = WriteStrategies.IsCompressionContaining(CurrentWriteStrategy);
        // A box the user can tick but the tier would silently ignore is exactly the "367 active"
        // trap (textures are material-tier, shader/mesh are fx-tier): tick state must equal
        // planned effect, so the tier gates Enable, not just the tooltip.
        var tier = CurrentTier;
        CompressShaderCheck.IsEnabled = tier >= RiskTier.Fx;
        MeshLodCheck.IsEnabled = tier >= RiskTier.Fx;
        MeshDecimateCheck.IsEnabled = tier >= RiskTier.Fx;
        CompressTexCheck.IsEnabled = tier >= RiskTier.Material;
        // Downscale is the mode switch under the texture master box, and the master box must
        // stay checked: unchecking 同分辨率 while a stale 降分辨率 tick survives would keep
        // textures compressing through TextureEnabled => Texture || TextureDownscale.
        TexDownscaleCheck.IsEnabled = CompressTexCheck.IsChecked == true && tier >= RiskTier.Material;
        DecimateSlider.IsEnabled = MeshDecimateCheck.IsChecked == true;
        DecimateValueText.Text = ((int)DecimateSlider.Value).ToString();
        // last, so the whitelist sees the panel/tier state just settled above
        UpdateShaderWhitelistVisibility();
        UpdateTextureWhitelistVisibility();
    }

    /// <summary>
    /// Unchecks compression boxes the current tier cannot execute (tier lowered, profile loaded,
    /// settings restored from an older build that allowed the stale tick). Raising the tier does
    /// nothing — ticking is always the user's deliberate call. Log explains every drop.
    /// </summary>
    private void NormalizeCompressionTiers(string cause)
    {
        var tier = CurrentTier;
        var dropped = new List<string>();
        void Drop(CheckBox box, string what, string needs)
        {
            if (box.IsChecked != true)
                return;
            box.IsChecked = false; // fires OnCompressionChanged; the guard below stops recursion
            dropped.Add($"{what}需{needs}档");
        }
        if (!_normalizingTiers)
        {
            _normalizingTiers = true;
            try
            {
                if (tier < RiskTier.Material)
                {
                    Drop(TexDownscaleCheck, "贴图降分辨率", "「材质」");
                    Drop(CompressTexCheck, "贴图压缩(同分辨率与降分辨率皆然)", "「材质」");
                }
                if (CompressTexCheck.IsChecked != true && TexDownscaleCheck.IsChecked == true)
                {
                    TexDownscaleCheck.IsChecked = false;
                    dropped.Add("贴图降分辨率需先勾「贴图同分辨率」");
                }
                if (tier < RiskTier.Fx)
                {
                    Drop(CompressShaderCheck, "shader 精简", "「特效(fx)」");
                    Drop(MeshLodCheck, "网格 LOD", "「特效(fx)」");
                    Drop(MeshDecimateCheck, "网格减面", "「特效(fx)」");
                }
            }
            finally
            {
                _normalizingTiers = false;
            }
        }
        UpdateCompressionUi();
        if (dropped.Count == 0)
            return;
        AppendLog($"{cause}:已取消勾选 {string.Join("、", dropped)}——当前档位下它们不会生效 / " +
                  $"unchecked (they cannot take effect at the current risk tier): {string.Join(", ", dropped)}.");
        if (!_loading)
            SaveSettings();
    }

    private bool _normalizingTiers;

    private void OnCompressionChanged(object? sender, RoutedEventArgs e)
    {
        if (_loading || _normalizingTiers)
            return;

        _materialConfirmed = false;
        MaterialConfirmPanel.IsVisible = false;
        NormalizeCompressionTiers("勾选变更 / option change");
        SaveSettings();
    }

    private void OnDecimateStrengthChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        DecimateValueText.Text = ((int)e.NewValue).ToString();
        if (_loading)
            return;

        SaveSettings();
    }

    private void OnWriteStrategyChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_loading)
            return;

        // Changing the strategy invalidates any pending confirmation, exactly like changing the tier.
        _materialConfirmed = false;
        MaterialConfirmPanel.IsVisible = false;
        UpdateCompressionUi();
        SaveSettings();
        AppendLog($"写法策略:{WriteStrategies.ToKey(CurrentWriteStrategy)} / write strategy “{WriteStrategies.ToKey(CurrentWriteStrategy)}”");
    }

    private void OnTierChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Selecting an item during construction must not persist a half-restored window
        // (that is exactly how the old checkbox lost its tick across restarts — see 85f908a).
        if (_loading)
            return;

        _materialConfirmed = false;
        MaterialConfirmPanel.IsVisible = false;
        SaveSettings();
        UpdateTierHint();
        NormalizeCompressionTiers("风险档调整 / tier change");
    }

    private void OnConfirmMaterialApply(object? sender, RoutedEventArgs e)
    {
        MaterialConfirmPanel.IsVisible = false;
        _materialConfirmed = true;
        // OnApply is an async void handler: confirming resumes it rather than awaiting it, exactly
        // as clicking the button would.
        OnApply(sender, e);
    }

    private void OnCancelMaterialApply(object? sender, RoutedEventArgs e)
    {
        // Cancelling is "not this time", not "change my saved preference": the tier box stays where
        // the user left it, and the next 应用 click has to pass this panel again.
        MaterialConfirmPanel.IsVisible = false;
        _materialConfirmed = false;
        SetStatus("已取消,未写入任何文件 / cancelled — nothing was written.", warn: true);
        AppendLog("材质确认被取消,未写入 / material confirmation cancelled, nothing written");
    }

    private void SaveSettings()
    {
        _settings.LastPreset = PresetId() ?? _settings.LastPreset;
        _settings.Language = LanguageId() ?? _settings.Language;
        _settings.SetTier(CurrentTier);
        _settings.SetWriteStrategy(CurrentWriteStrategy);
        _settings.Compression = CurrentCompression;
        if (_game != null)
            _settings.LastTargetPath = _game.TargetPath;
        SettingsStore.Save(_paths, _settings);
    }
}

/// <summary>One row of the shader whitelist: a graph the structural predicate accepts on this
/// client. <see cref="IsSelected"/> false = unticked = the graph stays completely untouched.
/// Primary label is the 繁體名 from <see cref="ShaderNames"/> (docs §3 table, provenance in the
/// tooltip); a name the table has no row for falls back to the verbatim disk filename rather than
/// an invented translation. Language preference only swaps which of the two leads.</summary>
public sealed class ShaderWhiteRow : INotifyPropertyChanged
{
    private bool _selected = true;

    public string Path { get; init; } = "";
    public long OriginalBytes { get; init; }
    public long SimplifiedBytes { get; init; }
    public string ZhName { get; init; } = "";
    public string NameSource { get; init; } = "";
    public bool EnglishFirst { get; init; }

    public string Name => System.IO.Path.GetFileName(Path);
    public string SizeText => $"{Sizes.FormatBytes(OriginalBytes)} → {Sizes.FormatBytes(SimplifiedBytes)}";

    public string Label => !EnglishFirst && ZhName.Length > 0 ? ZhName : Name;
    public string LabelSecondary => !EnglishFirst && ZhName.Length > 0 ? Name : ZhName;
    public bool HasSecondary => LabelSecondary.Length > 0;
    public string SearchText => $"{Path} {Name} {ZhName}".ToLowerInvariant();

    /// <summary>路径 + 名称来源逐字照抄实测表的标注(既有对照/新译/自译),自译不冒充官方。</summary>
    public string NameTip => ZhName.Length > 0
        ? $"{Path}\n名称来源:{NameSource} · 逐字节:文件名以磁盘为准"
        : $"{Path}\n繁体名表查无此文件名,按磁盘原名显示 / no shipped 繁體 name — showing the disk filename";

    public bool IsSelected
    {
        get => _selected;
        set
        {
            if (_selected == value)
                return;
            _selected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>One shader-root group of the whitelist (三根:特效/联赛地形/环境材质). The header
/// checkbox is three-state like the category groups; the expander folds the group's rows.
/// 折叠默认开着搜索才自动展开——见 <c>ApplyShaderWhiteFilter</c>.</summary>
// ---- shader 白名单:两级(用途桶 → 目录组 → 文件)。见 PsRules.ShaderTaxonomy。----

/// <summary>Level-2 group = directory under the bucket (first two segments, the same width the
/// texture list uses). Display is the raw leaf directory — shader directories carry no curated
/// 繁體 names; the meaning lives on the rows, which do.</summary>
public sealed class ShaderWhiteGroupNode : INotifyPropertyChanged
{
    private bool? _isSelected;
    private bool _expanded;

    public string Key { get; init; } = "";
    public string Display { get; init; } = "";
    public string Sublabel { get; init; } = "";
    public bool HasSublabel => Sublabel.Length > 0;
    public ObservableCollection<ShaderWhiteRow> Rows { get; } = [];

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
                return;
            _expanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }

    public bool? IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public void SetSelection(bool selected)
    {
        foreach (var row in Rows)
            row.IsSelected = selected;
        UpdateSelectionState();
    }

    public void UpdateSelectionState()
    {
        var selected = Rows.Count(r => r.IsSelected);
        IsSelected = selected == 0 ? false : selected == Rows.Count ? true : null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Level-1 bucket = purpose (外观特效 MTX/技能特效/通用著色图/环境特效/联赛地形/环境材质/其他);
/// its checkbox is a three-state master over every group under it.</summary>
public sealed class ShaderWhiteBucketNode : INotifyPropertyChanged
{
    private bool? _isSelected;
    private bool _expanded;

    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public int FileCount { get; init; }
    public ObservableCollection<ShaderWhiteGroupNode> Groups { get; } = [];

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
                return;
            _expanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }

    public bool? IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public void SetSelection(bool selected)
    {
        foreach (var group in Groups)
            group.SetSelection(selected);
        UpdateSelectionState();
    }

    public void UpdateSelectionState()
    {
        var rows = Groups.Sum(g => g.Rows.Count);
        var on = Groups.Sum(g => g.Rows.Count(r => r.IsSelected));
        IsSelected = rows == 0 ? false : on == 0 ? false : on == rows ? true : null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

// ---- 贴图白名单:两级(用途桶 → 目录组 → 文件)。见 PsRules.TextureTaxonomy。----

/// <summary>One texture file. Name is always the verbatim disk filename (no per-file 繁體 names exist
/// for art textures — the client's tables don't cover them), so unlike the shader row there is no
/// name table lookup; the 繁體 lives on the group header where the glossary can back it.</summary>
public sealed class TextureWhiteRow : INotifyPropertyChanged
{
    private bool _selected = true;

    public string Path { get; init; } = "";
    public long OriginalBytes { get; init; }
    public long CompressedBytes { get; init; }

    public string Name => System.IO.Path.GetFileName(Path);
    public string SizeText => $"{Sizes.FormatBytes(OriginalBytes)} → {Sizes.FormatBytes(CompressedBytes)}";
    public string SearchText => Path.ToLowerInvariant();

    public bool IsSelected
    {
        get => _selected;
        set
        {
            if (_selected == value)
                return;
            _selected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Level-2 group = a directory (first two path segments). Header shows the 繁體 name when
/// the glossary fully covers the leaf, else the raw directory name; the tooltip notes provenance.</summary>
public sealed class TextureGroupNode : INotifyPropertyChanged
{
    private bool? _isSelected;
    private bool _expanded;

    public string Key { get; init; } = "";
    public string Display { get; init; } = "";
    public string Sublabel { get; init; } = "";
    public bool HasSublabel => Sublabel.Length > 0;
    public ObservableCollection<TextureWhiteRow> Rows { get; } = [];

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
                return;
            _expanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }

    public bool? IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public void SetSelection(bool selected)
    {
        foreach (var row in Rows)
            row.IsSelected = selected;
        UpdateSelectionState();
    }

    public void UpdateSelectionState()
    {
        var n = Rows.Count(r => r.IsSelected);
        IsSelected = n == 0 ? false : n == Rows.Count ? true : null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Level-1 bucket = purpose (技能/环境/大师/联盟/共享库/根目录). Its checkbox is a
/// three-state master over every group under it.</summary>
public sealed class TextureBucketNode : INotifyPropertyChanged
{
    private bool? _isSelected;
    private bool _expanded;

    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public int FileCount { get; init; }
    public ObservableCollection<TextureGroupNode> Groups { get; } = [];

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
                return;
            _expanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }

    public bool? IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public void SetSelection(bool selected)
    {
        foreach (var group in Groups)
            group.SetSelection(selected);
        UpdateSelectionState();
    }

    public void UpdateSelectionState()
    {
        var rows = Groups.Sum(g => g.Rows.Count);
        var on = Groups.Sum(g => g.Rows.Count(r => r.IsSelected));
        IsSelected = rows == 0 ? false : on == 0 ? false : on == rows ? true : null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class CategoryRow : INotifyPropertyChanged
{
    private bool _selected;

    public string Id { get; init; } = "";
    public string Label { get; init; } = "";

    /// <summary>The other language, or null when both sides would say the same thing.</summary>
    public string? LabelSecondary { get; init; }
    public bool HasSecondary => LabelSecondary != null;
    public string FullLabel => LabelSecondary == null ? Label : $"{Label} / {LabelSecondary}";

    /// <summary>Lower-cased zh+en+id+group, so a search hits either language whichever one is primary.</summary>
    public string SearchText { get; init; } = "";

    public string Group { get; init; } = "";
    public int Count { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = [];

    /// <summary>Row language follows the 语言 setting like the label does; "files" alone looked out of place.</summary>
    public string CountText => EnglishCounts ? $"{Count} files" : $"{Count} 个文件";
    public bool EnglishCounts { get; init; }

    public bool IsSelected
    {
        get => _selected;
        set
        {
            if (_selected == value)
                return;
            _selected = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class CategoryGroupRow : INotifyPropertyChanged
{
    private bool? _isSelected;

    public string Group { get; init; } = "";
    public string Header { get; init; } = "";
    public ObservableCollection<CategoryRow> Categories { get; init; } = [];

    public bool? IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public void SetSelection(bool selected)
    {
        foreach (var category in Categories)
            category.IsSelected = selected;
        UpdateSelectionState();
    }

    public void UpdateSelectionState()
    {
        if (Categories.Count == 0)
        {
            IsSelected = false;
            return;
        }

        var selected = Categories.Count(c => c.IsSelected);
        IsSelected = selected == 0
            ? false
            : selected == Categories.Count
                ? true
                : null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>One entry of the risk-tier combo box. Kept as an explicit item type so the box can
/// show bilingual text while the code only ever reads the enum.</summary>
public sealed record TierItem(RiskTier Tier, string Label)
{
    public override string ToString() => Label;

    public static TierItem For(RiskTier tier) => tier switch
    {
        RiskTier.Material => new TierItem(RiskTier.Material, "含材质置空(危险)/ + blank materials (.mat)"),
        RiskTier.Fx => new TierItem(RiskTier.Fx, "含特效资源置空 / + blank effects (.pet/.epk/.fxgraph)"),
        _ => new TierItem(RiskTier.Safe, "安全:只动脚本 / Safe: script surgery only")
    };
}

/// <summary>One entry of the restore scope box; null tiers means "everything", which keeps the
/// whole-index restore path (and its byte-identical result) available.</summary>
public sealed record RestoreScopeItem(string Label, IReadOnlySet<RiskTier>? Tiers)
{
    public override string ToString() => Label;
}

/// <summary>One entry of the write-strategy combo box (see TierItem for why the label is a record).</summary>
public sealed record WriteStrategyItem(WriteStrategy Strategy, string Label)
{
    public override string ToString() => Label;

    public static WriteStrategyItem For(WriteStrategy strategy) => strategy switch
    {
        WriteStrategy.Empty => new WriteStrategyItem(WriteStrategy.Empty, "0 字节(旧行为)/ 0-byte file"),
        WriteStrategy.CompressionOnly => new WriteStrategyItem(WriteStrategy.CompressionOnly, "只渲染压缩 / Render-compress only"),
        WriteStrategy.CompressThenTemplate => new WriteStrategyItem(WriteStrategy.CompressThenTemplate, "先压缩,无法压缩则合法空资源 / Compress, else valid empty"),
        WriteStrategy.CompressThenEmpty => new WriteStrategyItem(WriteStrategy.CompressThenEmpty, "先压缩,无法压缩则 0 字节 / Compress, else 0-byte"),
        _ => new WriteStrategyItem(WriteStrategy.Template, "合法空资源 / valid empty resource")
    };
}

/// <summary>
/// Preset / language drop-down items. Avalonia shows <c>ToString()</c>, so the label is what the
/// player reads; <see cref="Id"/> is what profiles, settings and the rule pack's preset map key on.
/// Reading the selection goes through <c>PresetId</c>/<c>LanguageId</c> rather than a cast, because a
/// profile or a test may hand back the bare token.
/// </summary>
public sealed record PresetItem(string Id, string Label)
{
    public override string ToString() => Label;
}

public sealed record LanguageItem(string Id, string Label)
{
    public override string ToString() => Label;
}

public sealed record GroupFilterItem(string Id, string Label)
{
    public override string ToString() => Label;
}