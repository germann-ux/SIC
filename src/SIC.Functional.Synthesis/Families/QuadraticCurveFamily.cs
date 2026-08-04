using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class QuadraticCurveFamily : IFunctionalFamily
{
    public string Name => "quadratic-implicit-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var b = context.Region.Bounds;
        if (b.Width < 2 || b.Height < 2) return new([], 1, ["DegenerateBounds"]);
        var candidates = new[]
        {
            (Cx: b.X + b.Width / 2f, Cy: b.Y + b.Height / 2f, Rx: b.Width / 2f, Ry: b.Height / 2f),
            (Cx: (float)context.Moments.CentroidX, Cy: (float)context.Moments.CentroidY,
                Rx: 2f * MathF.Sqrt((float)context.Moments.VarianceX),
                Ry: 2f * MathF.Sqrt((float)context.Moments.VarianceY))
        };
        var proposals = new List<FunctionalFitProposal>();
        var seen = new HashSet<(float, float, float, float)>();
        int iterations = 0;
        foreach (var candidate in candidates)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            if (iterations >= context.IterationBudget || candidate.Rx <= 0 || candidate.Ry <= 0 ||
                !float.IsFinite(candidate.Rx) || !float.IsFinite(candidate.Ry) ||
                !seen.Add((candidate.Cx, candidate.Cy, candidate.Rx, candidate.Ry))) continue;
            iterations++;
            var eb = new ExpressionBuilder(b, context.Profile.Limits);
            ushort dx = eb.Binary(FunctionalOpcode.Subtract, eb.X(), eb.Constant(candidate.Cx));
            ushort dy = eb.Binary(FunctionalOpcode.Subtract, eb.Y(), eb.Constant(candidate.Cy));
            ushort normalizedX = eb.Binary(FunctionalOpcode.Multiply, dx, eb.Constant(1f / candidate.Rx));
            ushort normalizedY = eb.Binary(FunctionalOpcode.Multiply, dy, eb.Constant(1f / candidate.Ry));
            ushort xTerm = eb.Binary(FunctionalOpcode.Multiply, normalizedX, normalizedX);
            ushort yTerm = eb.Binary(FunctionalOpcode.Multiply, normalizedY, normalizedY);
            ushort sum = eb.Binary(FunctionalOpcode.Add, xTerm, yTerm);
            ushort root = eb.Binary(FunctionalOpcode.Subtract, sum, eb.Constant(1));
            proposals.Add(FunctionalFitProposal.Mask(eb.Build(root)));
        }
        return proposals.Count == 0 ? new([], Math.Max(1, iterations), ["DegenerateQuadratic"])
            : new(proposals, iterations, []);
    }
}
