using SIC.Compiler;

namespace SIC.Selection;

public static class UnifiedCandidateSelector
{
    public static CandidateArtifact Select(IEnumerable<CandidateEvaluation> evaluations, bool exactRequired)
    {
        var admissible = evaluations.Where(x => x.Artifact is not null)
                             .Select(x => x.Artifact!)
                             .Where(x => !exactRequired || x.Error.Exact)
                             .ToList();
        if (admissible.Count == 0)
            throw new InvalidOperationException("No admissible candidate.");
        var frontier = admissible.Where(a => !admissible.Any(b => !ReferenceEquals(a, b) && Dominates(b, a))).ToList();
        return frontier.OrderBy(x => x.ArtifactBytes)
            .ThenBy(x => x.ExecutionWork)
            .ThenBy(x => x.ValidationWork)
            .ThenBy(x => x.PeakMemoryBound)
            .ThenBy(x => x.Error.MaxChannelError)
            .ThenBy(x => x.Error.DifferingPixels)
            .ThenBy(x => x.Error.SquaredError)
            .ThenBy(x => Convert.ToHexString(x.Sha256.AsSpan()), StringComparer.Ordinal)
            .First();
    }
    private static bool Dominates(CandidateArtifact a, CandidateArtifact b)
    {
        bool all = a.Error.MaxChannelError <= b.Error.MaxChannelError &&
                   a.Error.DifferingPixels <= b.Error.DifferingPixels && a.Error.SquaredError <= b.Error.SquaredError &&
                   a.ArtifactBytes <= b.ArtifactBytes && a.ValidationWork <= b.ValidationWork &&
                   a.ExecutionWork <= b.ExecutionWork && a.PeakMemoryBound <= b.PeakMemoryBound;
        bool one = a.Error != b.Error || a.ArtifactBytes < b.ArtifactBytes || a.ValidationWork < b.ValidationWork ||
                   a.ExecutionWork < b.ExecutionWork || a.PeakMemoryBound < b.PeakMemoryBound;
        return all && one;
    }
}
