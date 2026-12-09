using System.Text.Json;
using System.Text.Json.Serialization;

namespace PsRules;

/// <summary>
/// Traditional-Chinese display names for individual <c>.fxgraph</c> files, keyed by (lower-cased)
/// filename — the GUI shader whitelist gives every row its 繁體名 the way the category list does.
///
/// The table is generated verbatim from the human-checked per-filename survey in
/// <c>docs/shader-simplify.md §3</c> (regenerate with <c>scripts/shader-names.py</c>), and it
/// carries that table's provenance distinction (docs/zh-labels.md): 既有对照 is copied from the
/// shipped named table, 新译/自译(词表)/自译·含未译词元 are ours at varying confidence. The source
/// string reaches the row tooltip — an invented name shown without its provenance is the mistake
/// this whole pipeline exists to prevent (「别自造用户可见的名字」).
///
/// Lookup is by filename, not full path: the survey is per unique name, and the same name's copies
/// share its label even where their accept/refuse status differs (status is a per-file fact the
/// whitelist list resolves by running the real predicate).
/// </summary>
public static class ShaderNames
{
    private const string Resource = "PsRules.Labels.shader-names.json";

    public sealed record Entry(string Zh, string Source, string Root, int Files);

    private sealed class NameFile
    {
        [JsonPropertyName("generatedFrom")] public string? GeneratedFrom { get; set; }
        [JsonPropertyName("labels")] public Dictionary<string, NameRow>? Labels { get; set; }
    }

    private sealed class NameRow
    {
        [JsonPropertyName("zh")] public string? Zh { get; set; }
        [JsonPropertyName("src")] public string? Source { get; set; }
        [JsonPropertyName("root")] public string? Root { get; set; }
        [JsonPropertyName("files")] public int Files { get; set; } = 1;
    }

    private static readonly Lazy<Dictionary<string, Entry>> Loaded = new(Build);

    private static Dictionary<string, Entry> Build()
    {
        var map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(ShaderNames).Assembly.GetManifestResourceStream(Resource);
        if (stream == null)
            return map;
        var file = JsonSerializer.Deserialize<NameFile>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (file?.Labels == null)
            return map;
        foreach (var (name, row) in file.Labels)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(row.Zh))
                continue;
            map[name] = new Entry(row.Zh!, row.Source ?? "", row.Root ?? "", row.Files);
        }
        return map;
    }

    /// <summary>Filename → entry, for coverage assertions and diagnostics.</summary>
    public static IReadOnlyDictionary<string, Entry> All => Loaded.Value;

    public static bool TryGet(string pathOrName, out Entry entry)
    {
        if (!string.IsNullOrWhiteSpace(pathOrName))
        {
            var name = System.IO.Path.GetFileName(pathOrName);
            if (Loaded.Value.TryGetValue(name, out var found))
            {
                entry = found;
                return true;
            }
        }
        entry = new Entry("", "", "", 0);
        return false;
    }
}
