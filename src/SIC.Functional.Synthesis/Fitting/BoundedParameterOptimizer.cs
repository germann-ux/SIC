using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Synthesis.Composition;
using SIC.Functional.Synthesis.Families;

namespace SIC.Functional.Synthesis.Fitting;

public sealed class BoundedParameterOptimizer
{
    public IReadOnlyList<FunctionalFitProposal> OptimizeWithinBudget(IEnumerable<FunctionalFitProposal> proposals,
        float step, int maximumIterations, CancellationToken cancellationToken,
        Func<FunctionalFitProposal, double> objective, out int iterations)
    {
        ArgumentNullException.ThrowIfNull(proposals);
        ArgumentNullException.ThrowIfNull(objective);
        if (maximumIterations <= 0) throw new ArgumentOutOfRangeException(nameof(maximumIterations));
        var evaluated = new List<(FunctionalFitProposal Proposal, double Score, string Hash)>();
        var hashes = new HashSet<string>(StringComparer.Ordinal);
        iterations = 0;
        foreach (var proposal in proposals)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (iterations >= maximumIterations) break;
            var quantizedExpression = FunctionalQuantizer.Quantize(proposal.Expression, step);
            float quantizedStroke = proposal.ApplicationMode == Contracts.Geometry.FunctionalApplicationMode.StrokeCurve
                ? QuantizePositive(proposal.StrokeWidth, step)
                : 0;
            var quantized = proposal with { Expression = quantizedExpression, StrokeWidth = quantizedStroke };
            string hash = FunctionalExpressionComposer.CanonicalHash(quantizedExpression) +
                $"|{quantized.ApplicationMode}|{quantized.StrokeWidth:R}|{quantized.CurveSubdivisions}";
            iterations++;
            if (!hashes.Add(hash)) continue;
            double score = objective(quantized);
            if (double.IsFinite(score)) evaluated.Add((quantized, score, hash));
        }
        return evaluated.OrderBy(value => value.Score).ThenBy(value => value.Hash, StringComparer.Ordinal)
            .Select(value => value.Proposal).ToArray();

        static float QuantizePositive(float value, float quantum)
        {
            if (!float.IsFinite(value) || value <= 0) throw new ArgumentOutOfRangeException(nameof(value));
            double units = Math.Round((double)value / quantum, MidpointRounding.ToEven);
            double quantized = Math.Max(quantum, units * quantum);
            return quantized >= float.MaxValue ? float.MaxValue : (float)quantized;
        }
    }

    public IReadOnlyList<FunctionalExpression> QuantizeWithinBudget(IEnumerable<FunctionalExpression> expressions,
        float step, int maximumIterations, CancellationToken cancellationToken, out int iterations)
    {
        ArgumentNullException.ThrowIfNull(expressions);
        if (maximumIterations <= 0) throw new ArgumentOutOfRangeException(nameof(maximumIterations));
        var result = new List<FunctionalExpression>();
        iterations = 0;
        foreach (var expression in expressions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (iterations >= maximumIterations) break;
            result.Add(FunctionalQuantizer.Quantize(expression, step));
            iterations++;
        }
        return result;
    }
}
