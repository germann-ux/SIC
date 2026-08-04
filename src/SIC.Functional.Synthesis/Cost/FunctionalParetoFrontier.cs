using SIC.Functional.Contracts.Results;

namespace SIC.Functional.Synthesis.Cost;

public static class FunctionalParetoFrontier
{
    public static IReadOnlyList<FunctionalCandidate> Create(IEnumerable<FunctionalCandidate> candidates)
    {
        var materialized = candidates.ToArray();
        return materialized
        .Where(candidate => !materialized.Any(other => !ReferenceEquals(other, candidate) && Dominates(other, candidate)))
        .OrderBy(c => c.Metrics.Error.MaximumChannelError)
        .ThenBy(c => c.Metrics.Error.DifferentPixels)
        .ThenBy(c => c.Metrics.Error.MeanAbsoluteChannelError)
        .ThenBy(c => c.Metrics.Error.CoverageError)
        .ThenBy(c => c.Metrics.Error.BoundaryError)
        .ThenBy(c => c.Metrics.Error.DifferentPixelRatio)
        .ThenBy(c => c.Metrics.EstimatedBytes)
        .ThenBy(c => c.Metrics.CompileWork.StaticUnits)
        .ThenBy(c => c.Metrics.RenderWork.StaticUnits)
        .ThenBy(c => c.Metrics.Complexity.Nodes)
        .ThenBy(c => c.Metrics.NumericalRisk.ExtremeValues)
        .ThenBy(c => c.Metrics.WeightedScore)
        .ThenBy(c => c.Family, StringComparer.Ordinal)
        .ThenBy(c => c.QuantizedExpression.Nodes.Length)
        .ThenBy(c => c.QuantizedExpression.RootNode)
        .ToArray();
    }

    private static bool Dominates(FunctionalCandidate left, FunctionalCandidate right)
    {
        bool noWorse = left.Metrics.Error.DifferentPixels <= right.Metrics.Error.DifferentPixels &&
            left.Metrics.Error.MaximumChannelError <= right.Metrics.Error.MaximumChannelError &&
            left.Metrics.Error.MeanAbsoluteChannelError <= right.Metrics.Error.MeanAbsoluteChannelError &&
            left.Metrics.Error.CoverageError <= right.Metrics.Error.CoverageError &&
            left.Metrics.Error.BoundaryError <= right.Metrics.Error.BoundaryError &&
            left.Metrics.EstimatedBytes <= right.Metrics.EstimatedBytes &&
            left.Metrics.CompileWork.StaticUnits <= right.Metrics.CompileWork.StaticUnits &&
            left.Metrics.RenderWork.StaticUnits <= right.Metrics.RenderWork.StaticUnits &&
            left.Metrics.Complexity.Nodes <= right.Metrics.Complexity.Nodes &&
            Risk(left) <= Risk(right);
        bool better = left.Metrics.Error.DifferentPixels < right.Metrics.Error.DifferentPixels ||
            left.Metrics.Error.MaximumChannelError < right.Metrics.Error.MaximumChannelError ||
            left.Metrics.Error.MeanAbsoluteChannelError < right.Metrics.Error.MeanAbsoluteChannelError ||
            left.Metrics.Error.CoverageError < right.Metrics.Error.CoverageError ||
            left.Metrics.Error.BoundaryError < right.Metrics.Error.BoundaryError ||
            left.Metrics.EstimatedBytes < right.Metrics.EstimatedBytes ||
            left.Metrics.CompileWork.StaticUnits < right.Metrics.CompileWork.StaticUnits ||
            left.Metrics.RenderWork.StaticUnits < right.Metrics.RenderWork.StaticUnits ||
            left.Metrics.Complexity.Nodes < right.Metrics.Complexity.Nodes ||
            Risk(left) < Risk(right);
        return noWorse && better;
    }

    private static int Risk(FunctionalCandidate candidate) => candidate.Metrics.NumericalRisk.ExtremeValues +
        candidate.Metrics.NumericalRisk.SensitiveOperations + candidate.Metrics.NumericalRisk.DegenerateOperations +
        candidate.Metrics.NumericalRisk.PreventedNonFiniteValues;
}
