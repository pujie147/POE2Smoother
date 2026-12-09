using PsCli;
using PsCli.Commands;
using PsCore;

return Cli.Run(args);

internal static class Cli
{
    // 版本号不在这里硬编码:见 BuildInfo / Directory.Build.props(git tag 是唯一来源)。
    private static readonly HashSet<string> FlagOptions = new(StringComparer.Ordinal)
    {
        "help", "yes", "keep", "force", "json", "clean-custom", "clean-only",
        "dry-run", "include-experimental", "text", "prune",
        "compress-tex", "tex-downscale", "compress-shader", "mesh-lod", "mesh-decimate"
    };

    private static readonly HashSet<string> ValueOptions = new(StringComparer.Ordinal)
    {
        "index", "bundles", "filter", "limit", "out", "game-path", "backup-dir", "backup",
        "path", "content", "game", "ggpk", "pack", "preset", "ignore", "name", "build",
        "language", "profile", "categories", "action", "entry", "index-url", "experimental", "undo-tiers", "blank-style", "log",
        "decimate-strength", "shader-exclude", "texture-exclude"
    };

    public static int Run(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintHelp();
            return 0;
        }

        var command = args[0];
        ParsedArgs parsed;
        try
        {
            parsed = ParsedArgs.Parse(args.Skip(1).ToArray(), FlagOptions, ValueOptions);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 2;
        }

        if (parsed.HasFlag("help"))
        {
            PrintHelp();
            return 0;
        }

        try
        {
            return command switch
            {
                "inspect" => InspectCommand.Run(parsed),
                "peek" => PeekCommand.Run(parsed),
                "dump-paths" => DumpPathsCommand.Run(parsed),
                "read-file" => ReadFileCommand.Run(parsed),
                "detect" => DetectCommand.Run(parsed),
                "status" => StatusCommand.Run(parsed),
                "health" => HealthCommand.Run(parsed),
                "build-rules" => BuildRulesCommand.Run(parsed),
                "list-rules" => ListRulesCommand.Run(parsed),
                "plan" => PlanCommand.Run(parsed),
                "apply" => ApplyCommand.Run(parsed),
                "self-test" => SelfTestCommand.Run(parsed),
                "restore" => RestoreCommand.Run(parsed),
                "backups" => BackupsCommand.Run(parsed),
                "profiles" => ProfileCommand.Run(parsed),
                "fixture" => FixtureCommand.Run(parsed),
                "version" => PrintVersion(),
                _ => UnknownCommand(command)
            };
        }
        catch (DllNotFoundException ex)
        {
            Console.Error.WriteLine("error: native Oodle library not found.");
            Console.Error.WriteLine($"       {ex.Message}");
            Console.Error.WriteLine(OperatingSystem.IsWindows()
                ? "       Windows: put oo2core.dll next to pscli.exe."
                : "       Linux: put liboo2core.so next to the pscli executable, or set LD_LIBRARY_PATH.");
            return 2;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"error: access denied while writing the game files: {ex.Message}");
            Console.Error.WriteLine(OperatingSystem.IsWindows()
                ? "       Right-click the terminal (or pscli.exe) and run it as administrator."
                : "       Check the file permissions of the game directory.");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: {ex.GetType().Name}: {ex.Message}");
            if (Environment.GetEnvironmentVariable("PSCLI_DEBUG") == "1")
                Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static int PrintVersion()
    {
        Console.WriteLine($"pscli {BuildInfo.Version}");
        return 0;
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"error: unknown command '{command}'");
        PrintHelp();
        return 2;
    }

    private static void PrintHelp()
    {
        Console.WriteLine($"""
pscli {BuildInfo.Version} - PoE2 client patcher (SteamOS / Windows, Steam or standalone)

Usage:
  pscli detect      [--json]
  pscli inspect     --index <Bundles2/_.index.bin> [--filter <prefix>] [--limit <n>] [--json]
  pscli peek        --index <Bundles2/_.index.bin>
  pscli dump-paths  --index <Bundles2/_.index.bin> --out <file.txt> [--filter <prefix>]
  pscli read-file   --index <Bundles2/_.index.bin> --path <metadata/path> [--out <file>] [--text]
  pscli build-rules [--index <...>|--game <root>|--ggpk <file>] [--out <pack.json>] [--name <name>] [--build <build>]
  pscli list-rules  [--pack <pack.json>] [--language zh|en] [--json]
  pscli plan        [--index <...>|--game <root>|--ggpk <file>] [--pack <pack.json>] --preset safe|clean|performance|full [--profile <name>] [--categories a,b] [--experimental safe|fx|material] [--json] [--out <plan.json>]
  pscli apply       [--index <...>|--game <root>|--ggpk <file>] [--pack <pack.json>] --preset safe|clean|performance|full [--profile <name>] [--categories a,b] [--yes] [--dry-run] [--force] [--experimental safe|fx|material] [--include-experimental]
  pscli status      [--index <...>|--game <root>|--ggpk <file>] [--json]
  pscli health      [--index <...>|--game <root>|--ggpk <file>] [--log <file>] [--json]
                    read-only: crosses the client log with the files this tool wrote, and lists any
                    complaint that names one of them. Exit code 7 when something is suspect
  pscli restore     [--index <...>|--game <root>|--ggpk <file>] [--backup <file>|--index-url <url>] [--undo-tiers safe,fx,material] [--clean-only] [--force] [--yes]
                    default is a safe per-file restore after a game update (changed files are kept); --force restores the whole backup
                    --undo-tiers restores only those tiers: e.g. "--undo-tiers material" gives the .mat files back
                    while keeping the .ao surgery and the blanked effect resources in place
  pscli profiles    --action list|show|save|delete [--name <name>] [--preset ...] [--categories ...] [--ignore <file>]
  pscli backups     [--prune]
  pscli self-test   --index <Bundles2/_.index.bin> [--game-path <metadata/path>] [--backup-dir <dir>] [--yes] [--keep] [--force]
  pscli fixture     --out <Bundles2-dir> [--path <metadata/path.ao>] [--content <text>]
  pscli version

Common options:
  --index <file>      Bundles2/_.index.bin
  --game <dir>        PoE2 game root (contains Bundles2 or Content.ggpk)
  --ggpk <file>       Standalone client Content.ggpk (experimental, writes in place)
  --pack <file>       Rule pack JSON (default: app data rulepacks/default.json)
  --preset <name>     safe (default), clean, performance, full
  --profile <name>    Load preset/categories/ignore from a saved profile
  --categories <a,b>  Restrict to these category ids
  --ignore <file>     Ignore list file
  --yes               Actually perform a modifying operation
  --dry-run           Build the plan without writing
  --force             Continue despite game running / changed index / existing custom bundles
  --experimental <tier>   Risk ceiling: safe/off (default) = .ao surgery + transparent .dds only;
                          fx = also blank .pet/.epk/.fxgraph/.aoc;
                          material = also blank .mat (materials are shared with ordinary
                          rendering, so this is the tier that can black out normal geometry)
  --include-experimental  Legacy alias for --experimental material (kept for old scripts)
  --blank-style <how>     Write strategy — how blanking and compression combine:
                          "template" (default) blank to a minimal valid empty resource;
                          "empty" blank to a 0-byte file (the pre-v1.3 behaviour);
                          "compress-only" only render-compress, never blank (uncompressible stays);
                          "compress-then-template" compress first, blank to a valid resource if impossible;
                          "compress-then-empty" compress first, blank to 0 bytes if impossible.
                          The compression class flags below need a compress-* strategy; given without
                          --blank-style they auto-select compress-then-template (old-script compat).
  --undo-tiers <list>     restore: comma-separated subset of safe,fx,material to undo (whole-index
                          options --backup/--index-url/--clean-only/--force cannot be combined with it)
  --json              JSON output

Rendering-side compression (plan/apply; experimental, keeps visuals, needs in-game verification):
  --texture-exclude <list> comma-separated .dds paths to leave completely untouched even with
                          --compress-tex/--tex-downscale on (the GUI texture whitelist's unticked rows)
  --compress-tex          particle textures: same-resolution BC7 -> BC1 (UV-safe, ~-50%).
                          Needs --experimental material; only opaque/cutout, smooth alpha skipped
  --tex-downscale         aggressive add-on to --compress-tex: also halve resolution.
                          Soft particles keep soft edges via BC3 (-75%), opaque via BC1 (-87%);
                          changes atlas UV cropping — use only after in-game A/B
  --compress-shader       structurally-safe .fxgraph graphs -> pass-through simplified graphs (needs fx tier)
  --shader-exclude <list> comma-separated .fxgraph paths to leave completely untouched even with
                          --compress-shader on (the GUI whitelist's unticked rows; needs fx tier)
  --mesh-lod              effect meshes -> official LOD1/LOD2 sibling when one exists (needs fx tier)
  --mesh-decimate         vertex-clustering decimation for meshes without a LOD sibling (fx tier)
  --decimate-strength <n> 0-100, higher = fewer triangles kept (default 50)
                          Compression never touches .pet configs or monster/gameplay assets.
                          A compress-* strategy compresses candidates first; "compress-then-*"
                          blanks the ones that cannot be compressed, "compress-only" leaves them.

Windows: a game installed under Program Files needs an elevated terminal for apply/restore.
Steam and standalone installs are detected automatically; set POE2_INDEX, POE2_ROOT or POE2_GGPK to override.

M0 diagnostics:
  inspect/peek/dump-paths/self-test/fixture operate directly on an index and do not use the rule pack.
""");
    }
}

internal sealed class ParsedArgs
{
    private readonly Dictionary<string, string> _values;
    private readonly HashSet<string> _flags;

    private ParsedArgs(Dictionary<string, string> values, HashSet<string> flags)
    {
        _values = values;
        _flags = flags;
    }

    public static ParsedArgs Parse(string[] args, HashSet<string> flagOptions, HashSet<string> valueOptions)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var flags = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"unexpected argument '{arg}'");

            var name = arg[2..];
            if (flagOptions.Contains(name))
            {
                flags.Add(name);
                continue;
            }

            if (!valueOptions.Contains(name))
                throw new ArgumentException($"unknown option '--{name}'");

            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"option '--{name}' requires a value");

            values[name] = args[++i];
        }

        return new ParsedArgs(values, flags);
    }

    public string? Get(string name) => _values.TryGetValue(name, out var value) ? value : null;

    public string Require(string name)
    {
        var value = Get(name);
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"missing required option '--{name}'");
        return value;
    }

    public bool HasFlag(string name) => _flags.Contains(name);
}