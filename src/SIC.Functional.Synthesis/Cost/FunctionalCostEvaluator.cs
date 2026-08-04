using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Core;

namespace SIC.Functional.Synthesis.Cost;

public static class FunctionalCostEvaluator
{
    public static FunctionalCandidateMetrics CreateMetrics(FunctionalExpression expression,
        CompiledFunctionalExpression compiled, int estimatedBytes, FunctionalArtifactScope scope,
        FunctionalErrorVector error, FunctionalRenderWork renderWork, FunctionalCostPolicy policy,
        int searchIterations, int exploredCandidates, int prunedCandidates, TimeSpan elapsed,
        int compositionNodes = 0, int preventedNonFiniteValues = 0)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(compiled);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(renderWork);
        ArgumentNullException.ThrowIfNull(policy);
        int[] fanOut = new int[expression.Nodes.Length];
        foreach (var node in expression.Nodes)
            foreach (ushort input in node.Inputs)
                fanOut[input] = checked(fanOut[input] + 1);
        var complexity = new FunctionalComplexityVector(expression.Nodes.Length, compiled.MaximumDepth,
            expression.Parameters.Length, fanOut.Length == 0 ? 0 : fanOut.Max(), compositionNodes);
        var risk = AnalyzeNumericalRisk(expression, preventedNonFiniteValues);
        double score = WeightedScore(expression, estimatedBytes, error, renderWork, complexity, risk, policy);
        if (!double.IsFinite(score)) throw new InvalidOperationException("The weighted cost score is not finite.");
        return new(estimatedBytes, scope, error, compiled.CompileWork, renderWork, complexity, risk,
            policy.Version, score, searchIterations, exploredCandidates, prunedCandidates, elapsed);
    }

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
        MeetsQuality(candidate.Metrics.Error, profile);

    public static bool MeetsQuality(FunctionalErrorVector error, FunctionalSynthesisProfile profile)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.QualityMode == FunctionalQualityMode.Exact)
            return error.DifferentPixels == 0 && error.DifferentPixelRatio == 0 &&
                error.MeanAbsoluteChannelError == 0 && error.MaximumChannelError == 0 &&
                error.CoverageError == 0 && error.BoundaryError == 0;
        return error.MaximumChannelError <= profile.MaximumChannelError &&
            error.DifferentPixelRatio <= profile.MaximumDifferentPixelRatio;
    }

    private static FunctionalNumericalRisk AnalyzeNumericalRisk(FunctionalExpression expression,
        int preventedNonFiniteValues)
    {
        int extreme = expression.Parameters.Count(IsExtreme) +
            expression.Nodes.Count(node => node.Opcode == FunctionalOpcode.Constant && IsExtreme(node.Immediate));
        int sensitive = expression.Nodes.Count(node => node.Opcode is FunctionalOpcode.Multiply or
            FunctionalOpcode.CircleSdf or FunctionalOpcode.RectangleSdf or FunctionalOpcode.SegmentSdf);
        int degenerate = 0;
        foreach (var node in expression.Nodes)
        {
            if (node.Opcode == FunctionalOpcode.CircleSdf && IsNonPositiveConstant(expression, node.Inputs[4])) degenerate++;
            if (node.Opcode == FunctionalOpcode.RectangleSdf &&
                (IsNonPositiveConstant(expression, node.Inputs[4]) || IsNonPositiveConstant(expression, node.Inputs[5]))) degenerate++;
            if (node.Opcode == FunctionalOpcode.SegmentSdf && IsNonPositiveConstant(expression, node.Inputs[6])) degenerate++;
        }
        return new(extreme, sensitive, degenerate, preventedNonFiniteValues);

        static bool IsExtreme(float value) => value != 0 &&
            (Math.Abs((double)value) > 1_000_000 || Math.Abs(value) < 1.17549435E-38f);
    }

    private static bool IsNonPositiveConstant(FunctionalExpression expression, ushort index)
    {
        var node = expression.Nodes[index];
        return node.Opcode == FunctionalOpcode.Constant && node.Immediate <= 0;
    }

    private static double WeightedScore(FunctionalExpression expression, int estimatedBytes,
        FunctionalErrorVector error, FunctionalRenderWork renderWork, FunctionalComplexityVector complexity,
        FunctionalNumericalRisk risk, FunctionalCostPolicy policy)
    {
        double size = estimatedBytes / 1024d;
        double quality = error.DifferentPixelRatio + error.MeanAbsoluteChannelError / 255d +
            error.MaximumChannelError / 255d + error.CoverageError + error.BoundaryError;
        double render = renderWork.StaticUnits / (double)expression.Limits.MaximumRenderWork;
        double nodeLimit = expression.Limits.MaximumNodes;
        double parameterLimit = Math.Max(1, expression.Limits.MaximumParameters);
        double structural = complexity.Nodes / nodeLimit + complexity.Depth / (double)expression.Limits.MaximumDepth +
            complexity.Parameters / parameterLimit + complexity.MaximumFanOut / nodeLimit +
            complexity.CompositionNodes / nodeLimit;
        double numerical = (risk.ExtremeValues + risk.SensitiveOperations + risk.DegenerateOperations +
            risk.PreventedNonFiniteValues) / nodeLimit;
        return policy.LambdaSize * size + policy.LambdaError * quality + policy.LambdaRender * render +
            policy.LambdaComplexity * structural + policy.LambdaNumericalRisk * numerical;
    }
}
