using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;

namespace SIC.Functional.Synthesis.Cost;

public static class FunctionalCostEvaluator
{
    public static int EstimateSingleRegionFullCanvas(FunctionalExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        const int containerHeader = 32, application = 8, bounds = 16;
        return checked(containerHeader + application + bounds + 4 + expression.Parameters.Length * 4 + expression.Nodes.Sum(n => 8 + n.Inputs.Length * 2));
    }

    public static int EstimateRegionalPayload(FunctionalExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return checked(16 + 4 + expression.Parameters.Length * 4 + expression.Nodes.Sum(n => 8 + n.Inputs.Length * 2));
    }

    public static bool MeetsQuality(FunctionalCandidate candidate, FunctionalSynthesisProfile profile) =>
        candidate.Metrics.Error.MaximumChannelError <= profile.MaximumChannelError &&
        candidate.Metrics.Error.DifferentPixelRatio <= profile.MaximumDifferentPixelRatio;
}
