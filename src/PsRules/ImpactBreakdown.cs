namespace PsRules;

public readonly record struct ImpactRow(string Key, int Count);

/// <summary>
/// Splits a plan into per-kind file counts so the GUI can show what an apply actually touches
/// instead of one opaque total (the "367 active" confusion: shader needs the fx tier, textures
/// the material tier — silently different candidate pools). Every change lands in exactly one
/// row, so the row counts always sum to <see cref="PatchPlan.Changes"/>. Texture rows are
/// mutually exclusive by construction: one apply runs exactly one DdsCodec branch
/// (<c>downscale ? CompressDownscale : CompressSameResolution</c>), never both on a file.
/// Lives outside PatchPlan on purpose: the CLI serializes PatchPlan and the test gates pin
/// that JSON shape — a computed property here would change it.
/// </summary>
public static class ImpactBreakdown
{
    public const string Shader = "shader";
    public const string TexSameRes = "texSameRes";
    public const string TexDownscale = "texDownscale";
    public const string MeshLod = "meshLod";
    public const string MeshDecimate = "meshDecimate";
    public const string BlankTemplate = "blankTemplate";
    public const string BlankEmpty = "blankEmpty";
    public const string Other = "other";

    /// <summary>Fixed row order; rows with zero count are included so the sum invariant is checkable.</summary>
    public static List<ImpactRow> Of(PatchPlan plan, CompressionOptions options, BlankStyle style)
    {
        var shader = 0; var texSame = 0; var texDown = 0; var meshLod = 0; var meshDec = 0;
        var blankTpl = 0; var blankZero = 0; var other = 0;
        foreach (var change in plan.Changes)
        {
            switch (change.Strategy)
            {
                case StrategyKind.SimplifyGraph: shader++; break;
                case StrategyKind.CompressDds:
                    if (options.TextureDownscale) texDown++; else texSame++;
                    break;
                case StrategyKind.SwapMeshLod: meshLod++; break;
                case StrategyKind.DecimateMesh: meshDec++; break;
                // .aoc has no known template (docs §6.1) — always 0 bytes, whatever the style says.
                case StrategyKind.Empty: blankZero++; break;
                case StrategyKind.NullPet:
                case StrategyKind.NullEffectPack:
                case StrategyKind.NullGraph:
                case StrategyKind.NullMaterial:
                    if (style == BlankStyle.Template) blankTpl++; else blankZero++;
                    break;
                default:
                    // StripAttachments (.ao script surgery), TransparentDds, anything future.
                    other++;
                    break;
            }
        }
        return
        [
            new(Shader, shader), new(TexSameRes, texSame), new(TexDownscale, texDown),
            new(MeshLod, meshLod), new(MeshDecimate, meshDec),
            new(BlankTemplate, blankTpl), new(BlankEmpty, blankZero), new(Other, other)
        ];
    }
}
