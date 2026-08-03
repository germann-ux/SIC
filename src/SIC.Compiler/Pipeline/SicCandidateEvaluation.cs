using SIC.Contracts.Models;

namespace SIC.Compiler.Pipeline;

public sealed record SicCandidateFidelity(
    bool DimensionsMatch,
    long DifferentPixels,
    double DifferentPixelRatio,
    double MeanAbsoluteChannelError,
    byte MaximumChannelError)
{
    public bool Exact => DimensionsMatch && DifferentPixels == 0;
}

/// <summary>A verified, materialized candidate eligible for a selection policy.</summary>
public sealed record SicCandidateEvaluation(
    SicCandidateProposal Proposal,
    SicProgram? MaterializedProgram,
    byte[]? SerializedBytes,
    SicCandidateFidelity? Fidelity,
    TimeSpan Elapsed,
    string? RejectionReason)
{
    public bool IsValid => MaterializedProgram is not null && SerializedBytes is not null && RejectionReason is null;
    public bool Exact => IsValid && Fidelity?.Exact == true;
}
