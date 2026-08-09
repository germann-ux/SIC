using SIC.Contracts.Unified;
using SIC.Format;
using SIC.Rendering;
using SIC.Validation;

namespace SIC.Runtime;

public sealed record Sic1ExecutionResult(SicScene Scene, ValidatedArtifact Artifact, Sic1Raster Raster);
public static class Sic1ExecutionPipeline
{
    public static Sic1ExecutionResult Execute(ReadOnlySpan<byte> bytes)
    {
        var owned = bytes.ToArray();
        var scene = Sic1Codec.Parse(owned);
        var validated = Sic1Validator.Validate(scene, owned);
        return new(scene, validated, Sic1Renderer.Render(validated));
    }
}
