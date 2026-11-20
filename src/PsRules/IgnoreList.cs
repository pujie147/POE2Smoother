namespace PsRules;

public sealed class IgnoreList
{
    private readonly List<string> _prefixes = [];

    public IReadOnlyList<string> Prefixes => _prefixes;

    public static IgnoreList Default()
    {
        var list = new IgnoreList();
        foreach (var line in DefaultEntries())
            list.Add(line);
        return list;
    }

    public static IEnumerable<string> DefaultEntries()
    {
        // Default policy: protect monsters, bosses and dangerous mechanics.
        // Player skills / MTX / league visuals remain selectable.
        yield return "metadata/monsters";
        yield return "metadata/effects/spells/monsters_effects/monster_mods";
        yield return "metadata/effects/spells/monsters_effects/league_azmeri/resources/wisp_doodads/wisp_sacred_big.ao";
        yield return "metadata/effects/spells/monsters_effects/league_azmeri/resources/wisp_doodads/fx/wisp_primal/idle_01/fwdline_big_sacred.pet";
        yield return "metadata/terrain/leagues/affliction/objects/afflictionator.ot";
        yield return "metadata/effects/environment/league_deepwater/water/water.ao";
        yield return "metadata/terrain/worldmaps/maps/doodads/maps/castaway01.ao";
        yield return "metadata/terrain/worldmaps/maps/doodads/maps/untaintedparadise01.ao";
    }

    public static IgnoreList Load(string path)
    {
        var list = new IgnoreList();
        foreach (var raw in File.ReadLines(path))
            list.Add(raw);
        return list;
    }

    public static IgnoreList FromLines(IEnumerable<string> lines)
    {
        var list = new IgnoreList();
        foreach (var line in lines)
            list.Add(line);
        return list;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllLines(path, Prefixes);
    }

    public void Add(string raw)
    {
        var line = Normalize(raw);
        if (line.Length == 0)
            return;
        if (!_prefixes.Contains(line, StringComparer.OrdinalIgnoreCase))
            _prefixes.Add(line);
    }

    public void AddRange(IEnumerable<string> lines)
    {
        foreach (var line in lines)
            Add(line);
    }

    public bool Remove(string raw)
    {
        var line = Normalize(raw);
        return _prefixes.RemoveAll(p => p.Equals(line, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    public bool IsIgnored(string path)
    {
        var normalized = Normalize(path);
        if (normalized.Length == 0)
            return false;

        foreach (var prefix in _prefixes)
        {
            if (normalized.Equals(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
            if (normalized.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static string Normalize(string raw)
    {
        var line = raw.Trim();
        if (line.StartsWith('#'))
            return "";
        var hash = line.IndexOf(" #", StringComparison.Ordinal);
        if (hash >= 0)
            line = line[..hash].Trim();
        line = line.Replace('\\', '/').TrimStart('/');
        line = line.TrimEnd('/');
        return line;
    }

    /// <summary>
    /// Add the prefixes a list text does not carry yet and touch nothing else: no reorder, no
    /// collapse, and every <c>#</c> comment and blank line stays exactly where the player put it.
    /// Needed because the list *text* is the storage, while <see cref="Normalize"/> returns "" for a
    /// comment and <see cref="Add"/> dedupes — so one round-trip through an <see cref="IgnoreList"/>
    /// silently deletes the player's own notes.
    ///
    /// The caller this exists for is a rule-pack rebuild (GUI 生成规则包 and <c>pscli build-rules</c>):
    /// <c>AppService.BuildRules</c> never passes a custom list, so <c>pack.Ignore</c> is always the
    /// built-in default, and merging it is the difference between "the defaults are back" and
    /// "your hand-written lines are gone". Idempotent: appending twice returns the same text.
    /// </summary>
    public static string AppendMissing(string? listText, IEnumerable<string> prefixes)
    {
        var text = listText ?? "";
        // The text is joined with Environment.NewLine but parsed with Split('\n') everywhere; keep
        // whichever ending this text already uses.
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        var known = new HashSet<string>(
            lines.Select(Normalize).Where(l => l.Length > 0),
            StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var raw in prefixes)
        {
            var prefix = Normalize(raw);
            if (prefix.Length == 0 || !known.Add(prefix))
                continue;

            lines.Add(prefix);
            added = true;
        }

        return added ? string.Join(newline, lines) : text;
    }
}