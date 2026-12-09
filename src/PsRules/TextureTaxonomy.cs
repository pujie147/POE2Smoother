using System.Text.Json;
using System.Text.Json.Serialization;

namespace PsRules;

/// <summary>
/// Two-level grouping for the texture whitelist (the recompression candidates under
/// <c>art/particles/</c>). Level 1 is a small fixed set of purpose buckets; level 2 is the
/// directory (first two path segments) so a big bucket like <c>environment_effects</c> or the
/// <c>masters</c> NPC set splits into selectable sub-groups.
///
/// Unlike shader graphs, particle texture directories have no per-file 繁體 names in the client:
/// the official glossary (scripts/mine-zh-names.py terms) covers only ~19% of the leaf tokens, so
/// a generated name for <c>ninjacop</c>/<c>bleednova</c>/<c>tileables</c> would be an invented
/// word — the exact mistake that got 68 hand-names overruled by the client's own tables
/// (docs/zh-labels.md, [[prefer-official-names]]). So a level-2 group shows its 繁體 name only
/// when the shipped table has a *complete* 词表 translation; otherwise it shows the verbatim
/// directory name (a real identifier the player can search). Level-1 bucket names are ours and are
/// hand-worded to the existing category-label style (技能/外观/环境…) — auditable, six of them.
///
/// <see cref="GroupOf"/> must stay byte-identical to <c>group_of()</c> in scripts/texture-group-names.py
/// (that script keys its table by this exact string); a mismatch silently turns every group raw.
/// </summary>
public static class TextureTaxonomy
{
    private const string Prefix = "art/particles/";

    public sealed record Group(string Key, string RawLeaf);

    public static bool TryClassify(string path, out string bucketKey, out string bucketZh,
        out Group group)
    {
        bucketKey = bucketZh = "";
        group = new Group("", "");
        if (path is null)
            return false;
        var normalized = path.Replace('\\', '/');
        if (!normalized.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return false;

        var rest = normalized[Prefix.Length..];
        var dir = rest.Contains('/') ? rest[..rest.LastIndexOf('/')] : "";
        if (dir.Length == 0)
        {
            group = new Group("(root)", "(根目录散图)");
            bucketKey = "root";
            bucketZh = "根目录散图";
            return true;
        }

        var segments = dir.Split('/');
        var key = string.Join('/', segments.Take(2));
        var leaf = segments[^1];
        group = new Group(key, leaf);

        (bucketKey, bucketZh) = BucketOf(segments[0]);
        return true;
    }

    // 一级桶:按首目录名归类。顺序即优先级,先匹配先归。keywords 全小写、子串匹配。
    private static (string, string) BucketOf(string top)
    {
        var t = top.ToLowerInvariant();
        if (t is "fxlib" or "lib" or "general" or "misc" or "materials" or "textures")
            return ("shared", "共享资源库");
        if (t == "masters" || t.StartsWith("master_"))
            return ("masters", "大师特效");
        if (t is "environment_effects" || t.StartsWith("environment") ||
            t.StartsWith("ground_effect") || t.StartsWith("weather") || t is "terrain" or "props")
            return ("environment", "环境与地面");
        if (ContainsAny(t, "vaal", "abyss", "delirium", "breach", "incursion", "ritual", "expedition",
                "harbinger", "blight", "ultimatum", "purge", "league", "cyclone", "conduit", "sigil",
                "ascendancy", "pantheon", "obelysk"))
            return ("league", "联盟与升华");
        if (t.StartsWith("mtx") || t.Contains("microtransaction") || t is "cosmetic" or "skins")
            return ("mtx", "外观贴图");
        return ("skill", "技能与战斗");
    }

    private static bool ContainsAny(string s, params string[] needles)
    {
        foreach (var n in needles)
            if (s.Contains(n, StringComparison.Ordinal))
                return true;
        return false;
    }

    // ---- 二级组名表(嵌入) ----

    private sealed class NameRow
    {
        [JsonPropertyName("zh")] public string? Zh { get; set; }
        [JsonPropertyName("src")] public string? Source { get; set; }
        [JsonPropertyName("raw")] public string? Raw { get; set; }
        [JsonPropertyName("files")] public int Files { get; set; }
    }

    private sealed class GroupFile
    {
        [JsonPropertyName("labels")] public Dictionary<string, NameRow>? Labels { get; set; }
    }

    private static readonly Lazy<Dictionary<string, NameRow>> Table = new(Load);

    private static Dictionary<string, NameRow> Load()
    {
        var map = new Dictionary<string, NameRow>(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(TextureTaxonomy).Assembly
            .GetManifestResourceStream("PsRules.Labels.texture-group-names.json");
        if (stream == null)
            return map;
        var file = JsonSerializer.Deserialize<GroupFile>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (file?.Labels == null)
            return map;
        foreach (var (key, row) in file.Labels)
            if (!string.IsNullOrWhiteSpace(key))
                map[key] = row;
        return map;
    }

    /// <summary>组键 → 显示名。只有词表全译(src=自译(词表)/新译)才回中文,否则回 null 让调用方
    /// 用磁盘原名——绝不把「environment 效果s」这种半截机翻摆到界面上。</summary>
    public static string? OfficialName(string groupKey)
    {
        if (groupKey.Length == 0 || !Table.Value.TryGetValue(groupKey, out var row))
            return null;
        if (string.IsNullOrWhiteSpace(row.Zh))
            return null;
        return row.Source is "自译(词表)" or "新译" ? row.Zh : null;
    }

    /// <summary>词表是否给了这个组一个(可能含未译词元的)名字——供 tooltip 说明来源。</summary>
    public static string? Provenance(string groupKey) =>
        Table.Value.TryGetValue(groupKey, out var row) ? row.Source : null;

    /// <summary>Group keys the shipped table has a full 词表 name for (coverage test).</summary>
    public static int NamedGroupCount
    {
        get
        {
            var n = 0;
            foreach (var row in Table.Value.Values)
                if (row.Source is "自译(词表)" or "新译" && !string.IsNullOrWhiteSpace(row.Zh))
                    n++;
            return n;
        }
    }
}
