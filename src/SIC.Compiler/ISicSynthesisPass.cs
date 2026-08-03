using SIC.Contracts.Models;
using SIC.Rendering;

namespace SIC.Compiler;

/// <summary>Produces one complete, exact-core candidate from a canonical RGBA8 raster.</summary>
public interface ISicSynthesisPass
{
    string Strategy { get; }

    SicSynthesisPassResult Synthesize(SicImage raster);
}

public sealed record SicSynthesisPassResult(
    bool Applicable,
    SicProgram? Program,
    int? EstimatedBytes = null,
    string? Reason = null)
{
    public static SicSynthesisPassResult Candidate(SicProgram program, int? estimatedBytes = null) =>
        new(true, program ?? throw new ArgumentNullException(nameof(program)), estimatedBytes);

    public static SicSynthesisPassResult NotApplicable(string reason) =>
        new(false, null, null, reason ?? throw new ArgumentNullException(nameof(reason)));
}
