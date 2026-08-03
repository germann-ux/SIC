namespace SIC.Compiler.Pipeline;

public interface ISicCandidateSelectionPolicy
{
    SicCandidateEvaluation? Select(IReadOnlyList<SicCandidateEvaluation> candidates);
}

/// <summary>Preserves Exact Core v0.1 behavior: only exact candidates may win.</summary>
public sealed class SicSmallestExactCandidatePolicy : ISicCandidateSelectionPolicy
{
    public SicCandidateEvaluation? Select(IReadOnlyList<SicCandidateEvaluation> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        return candidates
            .Where(candidate => candidate.Exact)
            .MinBy(candidate => candidate.SerializedBytes!.Length);
    }
}
