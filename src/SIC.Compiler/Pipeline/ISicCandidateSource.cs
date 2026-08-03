using SIC.Contracts.Models;

namespace SIC.Compiler.Pipeline;

/// <summary>
/// Produces complete SIC program proposals. Sources may perform analysis in several
/// internal stages, but must not mutate the canonical source raster.
/// </summary>
public interface ISicCandidateSource
{
    string Name { get; }

    SicCandidateSourceResult CreateCandidates(SicSynthesisContext context);
}

public sealed record SicCandidateSourceResult(
    IReadOnlyList<SicCandidateProposal> Candidates,
    string? NotApplicableReason = null)
{
    public static SicCandidateSourceResult From(params SicCandidateProposal[] candidates) =>
        new(candidates ?? throw new ArgumentNullException(nameof(candidates)));

    public static SicCandidateSourceResult NotApplicable(string reason) =>
        new(Array.Empty<SicCandidateProposal>(),
            reason ?? throw new ArgumentNullException(nameof(reason)));
}

public sealed record SicCandidateProposal(
    string Strategy,
    SicProgram Program,
    int? EstimatedBytes = null,
    string? Description = null)
{
    public SicCandidateProposal Validate()
    {
        if (string.IsNullOrWhiteSpace(Strategy))
            throw new ArgumentException("Candidate strategy cannot be empty.", nameof(Strategy));
        ArgumentNullException.ThrowIfNull(Program);
        return this;
    }
}
