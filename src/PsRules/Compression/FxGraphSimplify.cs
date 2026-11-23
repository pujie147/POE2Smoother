using System.Text;
using System.Text.Json;

namespace PsRules.Compression;

/// <summary>
/// .fxgraph simplification by contract-preserving pass-through, not blanking. Version-6 graphs
/// read registers through InputX nodes and write them back through X nodes; the complex math in
/// between (fresnel rims, mask blending, channel switches) is what costs pixel work. We keep
/// every Input node, every custom_parameter declaration (so material bindings still resolve),
/// and each register node that has a paired InputX, and rewire InputX straight to X. Base
/// albedo/emissive survive; the expensive shading math is gone.
///
/// Safety is decided by the OUTPUTS, not by the graph shape or file name: a pass-through graph
/// may only write registers from <see cref="PassThroughRegisters"/> — the shading/plumbing set
/// actually paired by the graphs verified in-game. Registers that qualify outside that set
/// (particle simulation like ParticlesUpdate::Position, vertex geometry like VertexPosition,
/// unknown temps) mean the graph feeds motion or geometry, and freezing them is a visual change
/// we refuse (docs/experimental-risk-tiers.md §2: motion carries direction information).
/// Graphs containing UV-scroll nodes are refused for the same reason. An unpaired register with
/// no custom_parameter exemption would be left unwritten (black patches) — such graphs are
/// refused too. Time-driven shading math (Spline/Timeline fades) is deleted by design; the
/// verified baseline graphs already did that. Everything refused returns null and the planner
/// falls back to blanking per write strategy.
/// </summary>
public static class FxGraphSimplify
{
    /// <summary>
    /// Output registers pass-through may write: exactly the set paired by the in-game-verified
    /// whitelist graphs (mask_fresnelstatic / mask_texturestatic and their copies), frozen 2026-11-23
    /// after a full-client census (docs §7.2). Widening this set is a one-line, auditable change and
    /// must be re-verified with realcheck + in-game A/B before shipping.
    /// </summary>
    internal static readonly IReadOnlySet<string> PassThroughRegisters =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "AlbedoColor", "EmissiveColor", "SpecularColor", "SpecularPower", "Glossiness",
            "TbnNormal", "TbnBasis", "WorldNormal", "SubsurfaceColor", "SubsurfaceTranslucency",
            "SubsurfaceTranslucency3", "SubsurfaceFrontScattering", "FresnelColor", "IndirectColor",
            "ReflectedColor", "TbnFiberDir", "WorldFiberDir", "FiberRoughness", "TangentRoughness",
            "HighlightModifier", "Height", "UV", "WorldPos", "PixelTmp5", "VertexUV", "VertexUV2",
            "VertexColor", "VertexProjectedPosition", "VertexNormal"
        };

    /// UV-animation masks: scrolling UVs carry directional motion, refuse the whole graph.
    /// Zero occurrences in the verified graphs (docs §7).
    private static readonly HashSet<string> UvScrollNodes = new(StringComparer.Ordinal)
    {
        "RotateUV", "FieldUvScaleMove"
    };

    public static byte[]? TrySimplify(byte[] original, string path)
    {
        // Self-defense: the planner only routes .fxgraph here, but the predicate is a public door.
        if (!path.EndsWith(".fxgraph", StringComparison.OrdinalIgnoreCase))
            return null;

        bool utf16;
        string text;
        if (original.Length >= 2 && original[0] == 0xFF && original[1] == 0xFE)
        {
            utf16 = true;
            text = Encoding.Unicode.GetString(original, 2, original.Length - 2);
        }
        else if (original.Length >= 2 && original[0] == 0xFE && original[1] == 0xFF)
        {
            return null; // big-endian: refuse rather than guess
        }
        else
        {
            utf16 = false;
            text = Encoding.UTF8.GetString(original).TrimStart('﻿');
        }

        // Cheap pre-gate: about two-thirds of client graphs are pre-v6 layouts this rewiring
        // cannot speak; skip their full parse. The DOM version check below stays the truth.
        if (!text.Contains("\"version\": 6") && !text.Contains("\"version\":6"))
            return null;

        Dictionary<string, object?>? root;
        try
        {
            root = JsonSerializer.Deserialize<Dictionary<string, object?>>(text);
        }
        catch (JsonException)
        {
            return null;
        }
        if (root == null)
            return null;
        if (!root.TryGetValue("version", out var verObj) || verObj is not JsonElement ver ||
            ver.ValueKind != JsonValueKind.Number || !ver.TryGetInt32(out var version) || version != 6)
            return null;
        if (!root.TryGetValue("nodes", out var nodesObj) || nodesObj is not JsonElement nodes ||
            nodes.ValueKind != JsonValueKind.Array)
            return null;
        if (!root.TryGetValue("links", out var linksObj) || linksObj is not JsonElement links ||
            links.ValueKind != JsonValueKind.Array)
            return null;

        // One pass over the nodes: classify once, derive kept list, pairing and gates from it.
        var infos = new List<(Dictionary<string, object?> Node, string? Type, int Index,
            string? Stage, bool HasCp)>();
        foreach (var nodeEl in nodes.EnumerateArray())
        {
            if (nodeEl.ValueKind != JsonValueKind.Object)
                return null;
            var node = JsonSerializer.Deserialize<Dictionary<string, object?>>(nodeEl.GetRawText())!;
            string? type = node.TryGetValue("type", out var typeObj) && typeObj is JsonElement typeEl &&
                typeEl.ValueKind == JsonValueKind.String ? typeEl.GetString() : null;
            int index = node.TryGetValue("index", out var idxObj) && idxObj is JsonElement idxEl &&
                idxEl.ValueKind == JsonValueKind.Number && idxEl.TryGetInt32(out var ix) ? ix : 0;
            string? stage = node.TryGetValue("stage", out var stObj) && stObj is JsonElement stEl &&
                stEl.ValueKind == JsonValueKind.String ? stEl.GetString() : null;
            infos.Add((node, type, index, stage, node.ContainsKey("custom_parameter")));
        }
        var originalCount = infos.Count;

        var inputs = new List<(string Type, int Index, string? Stage)>();
        var inputTuples = new HashSet<(string, int, string?)>();
        var inputNames = new HashSet<string>(StringComparer.Ordinal);
        var sinkTuples = new HashSet<(string, int, string?)>();
        foreach (var (_, type, index, stage, _) in infos)
        {
            if (type == null)
                continue;
            if (type.StartsWith("Input", StringComparison.Ordinal))
            {
                inputs.Add((type, index, stage));
                inputTuples.Add((type, index, stage));
                inputNames.Add(type["Input".Length..]);
            }
            else
            {
                if (UvScrollNodes.Contains(type))
                    return null; // UV-animation mask: motion, refused
                sinkTuples.Add((type, index, stage));
            }
        }

        // Refusal gates over the sinks, before any rewriting:
        //  - P0: every paired register must be a pass-through-safe output name (motion/geometry/
        //        unknown temps disqualify the whole graph).
        //  - P1: an unpaired sink that looks like a register (has a stage, or an Input<Name> twin
        //        exists) and is not a custom_parameter declaration would end up unwritten after
        //        rewiring — black patches. Refuse. cp declarations are exempt: they stay inert,
        //        which is what the verified graphs do.
        foreach (var (_, type, index, stage, hasCp) in infos)
        {
            if (type == null || type.StartsWith("Input", StringComparison.Ordinal))
                continue;
            var paired = inputTuples.Contains(("Input" + type, index, stage));
            if (paired)
            {
                if (!PassThroughRegisters.Contains(type))
                    return null;
            }
            else if (!hasCp && (stage != null || inputNames.Contains(type)))
            {
                return null;
            }
        }

        var kept = new List<Dictionary<string, object?>>();
        var newLinks = new List<Dictionary<string, object?>>();

        // Inputs always survive; custom_parameter declarations survive so .mat bindings keep
        // resolving; non-Input nodes without a declaration are dropped unless paired below.
        foreach (var (node, type, _, _, hasCp) in infos)
        {
            if (type == null)
                continue;
            if (type.StartsWith("Input", StringComparison.Ordinal) || hasCp)
                kept.Add(node);
        }

        foreach (var (type, index, stage) in inputs)
        {
            var sinkType = type["Input".Length..];
            if (!sinkTuples.Contains((sinkType, index, stage)))
                continue;
            newLinks.Add(new Dictionary<string, object?>
            {
                ["src"] = Endpoint(type, index, stage, "output"),
                ["dst"] = Endpoint(sinkType, index, stage, "input")
            });
        }

        // Keep the register node of every InputX/X pair. A register without an Input counterpart
        // cannot be told apart from intermediate math, so it is dropped and stays unwritten —
        // except that graphs where that would bite (see P1) were already refused.
        foreach (var (node, type, index, stage, hasCp) in infos)
        {
            if (type == null || type.StartsWith("Input", StringComparison.Ordinal) || hasCp)
                continue;
            if (inputTuples.Contains(("Input" + type, index, stage)))
                kept.Add(node);
        }

        // Only worth writing when the math actually dominated the graph.
        if (kept.Count * 2 >= originalCount || newLinks.Count == 0)
            return null;

        root["nodes"] = kept;
        root["links"] = newLinks;
        root.Remove("unused_links");
        var json = JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true });
        var result = utf16 ? BlankTemplates.U16Le(json) : Encoding.UTF8.GetBytes(json);
        return result.Length < original.Length ? result : null;
    }

    private static Dictionary<string, object?> Endpoint(string type, int index, string? stage, string variable)
    {
        var ep = new Dictionary<string, object?>
        {
            ["type"] = type,
            ["index"] = index,
            ["variable"] = variable
        };
        if (stage != null)
            ep["stage"] = stage;
        return ep;
    }
}
