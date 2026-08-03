using SIC.Rendering;

namespace SIC.Compiler.Pipeline;

/// <summary>Immutable input and operational controls shared by candidate sources.</summary>
public sealed record SicSynthesisContext(
    SicImage Raster,
    SicCompilationLimits Limits,
    CancellationToken CancellationToken)
{
    public SicSynthesisContext(SicImage raster, SicCompilationLimits limits)
        : this(raster, limits, CancellationToken.None) { }
}

/// <summary>
/// Deterministic orchestration limits. Algorithm-specific search limits belong to
/// the candidate source and must not be expressed as wall-clock deadlines.
/// </summary>
public sealed record SicCompilationLimits(int MaximumCandidateCount = 1_024)
{
    public SicCompilationLimits Validate()
    {
        if (MaximumCandidateCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaximumCandidateCount));
        return this;
    }
}
