namespace PsRules;

/// <summary>
/// Two-level grouping for the shader whitelist, mirroring <see cref="TextureTaxonomy"/>: level 1 is
/// a purpose bucket, level 2 is the directory. The three shader roots are NOT the buckets — the
/// measured set is ~80% <c>metadata/effects/</c>, and the meaningful split lives one segment
/// deeper: 外观 MTX / 技能 / 通用著色图 / 环境 are different decisions a player makes, while an
/// "effects" bucket would bury 200 MTX graphs among the skill ones.
///
/// 桶名 are ours, hand-worded from frames the codebase already ships (RulePackBuilder.Classify 的
/// "外觀特效: "/"技能: "/"環境: " 前缀、GroupLabel 的 聯賽/環境材質) — a fixed, auditable list. An
/// unknown segment keeps its raw directory name rather than an invented translation
/// (「别自造用户可见的名字」); the rows themselves carry per-file 繁體 names from shader-names.json,
/// so a raw group header costs the player nothing it can't read.
///
/// Monsters never reach this: gameplay-protected paths are excluded by the scan before grouping,
/// so <c>spells/monsters_effects</c> has no bucket.
/// </summary>
public static class ShaderTaxonomy
{
    public sealed record Group(string Key, string RawLeaf);

    private const string EffectsRoot = "metadata/effects/";
    private const string LeaguesRoot = "metadata/terrain/leagues/";
    private const string MaterialsRoot = "metadata/materials/environment/";

    public static bool TryClassify(string path, out string bucketKey, out string bucketZh, out Group group)
    {
        bucketKey = bucketZh = "";
        group = new Group("", "");
        if (string.IsNullOrEmpty(path))
            return false;
        var normalized = path.Replace('\\', '/');

        if (normalized.StartsWith(EffectsRoot, StringComparison.OrdinalIgnoreCase))
        {
            var dir = DirSegments(normalized[EffectsRoot.Length..]);
            if (dir.Length == 0)
                return false; // loose files directly under the effects root: no bucket to name — refuse
            (bucketKey, bucketZh) = BucketOf(dir[0]);
            group = GroupOf(dir[1..]);
            return true;
        }
        if (normalized.StartsWith(LeaguesRoot, StringComparison.OrdinalIgnoreCase))
        {
            bucketKey = "leagues";
            bucketZh = "联赛地形";
            group = GroupOf(DirSegments(normalized[LeaguesRoot.Length..]));
            return true;
        }
        if (normalized.StartsWith(MaterialsRoot, StringComparison.OrdinalIgnoreCase))
        {
            // 环境材质的 .fxgraph 散落在根目录(实测表 §1),没有第二层可分。
            bucketKey = "materials";
            bucketZh = "环境材质";
            group = new Group("(root)", "(本目录散图)");
            return true;
        }
        return false;
    }

    // effects 下的一级目录 → 桶。已知目录用代码里既有的中文框架词;查不到的保持磁盘原名,不硬造。
    private static (string, string) BucketOf(string top)
    {
        return top.ToLowerInvariant() switch
        {
            "microtransactions" => ("mtx", "外观特效 MTX"),
            "spells" => ("spells", "技能特效"),
            "graphs" => ("graphs", "通用著色图"),
            "environment" => ("envfx", "环境特效"),
            "weather_attachments" => ("weather", "天气特效"),
            "quest" => ("quest", "任务场景"),
            "auras" => ("auras", "光环"),
            "statusailments" => ("status", "状态异常"),
            "misc" => ("misc", "其他特效"),
            var other => (other, other)
        };
    }

    // 组键 = 桶之下前两段目录(与 TextureTaxonomy 同宽度);末段做显示名。
    private static Group GroupOf(string[] dirAfterTop)
    {
        if (dirAfterTop.Length == 0)
            return new Group("(root)", "(本目录散图)");
        var depth = System.Math.Min(2, dirAfterTop.Length);
        return new Group(string.Join('/', dirAfterTop[..depth]), dirAfterTop[depth - 1]);
    }

    private static string[] DirSegments(string rest)
    {
        var slash = rest.LastIndexOf('/');
        var dir = slash < 0 ? "" : rest[..slash];
        return dir.Length == 0 ? [] : dir.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
