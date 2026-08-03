using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Fitting;

public sealed class BoundedParameterOptimizer
{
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
