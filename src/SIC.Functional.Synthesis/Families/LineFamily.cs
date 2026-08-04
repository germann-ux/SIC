using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class LineFamily : IFunctionalFamily
{
    public string Name => "line-implicit-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var b = context.Region.Bounds;
        var mask = context.Region.CoverageMask;
        int covered = 0;
        foreach (byte value in mask) if (value != 0) covered++;
        if (covered == 0 || covered == mask.Length)
            return new([], 1, [covered == 0 ? "EmptyMask" : "NoInternalBoundary"]);

        (float A, float B)[] orientations =
        [
            (1, 0), (0, 1), (1, 1), (1, -1),
            (0.9238795f, 0.3826834f), (0.9238795f, -0.3826834f),
            (0.7071068f, 0.7071068f), (0.7071068f, -0.7071068f),
            (0.3826834f, 0.9238795f), (0.3826834f, -0.9238795f)
        ];
        var output = new List<FunctionalFitProposal>();
        int iterations = 0;
        foreach ((float a, float coefficientY) in orientations)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            if (++iterations > context.IterationBudget) break;
            float maxPositive = float.NegativeInfinity, minPositive = float.PositiveInfinity;
            float maxNegative = float.NegativeInfinity, minNegative = float.PositiveInfinity;
            for (int localY = 0; localY < b.Height; localY++)
                for (int localX = 0; localX < b.Width; localX++)
                {
                    float projection = a * (b.X + localX + .5f) + coefficientY * (b.Y + localY + .5f);
                    if (mask[localY * b.Width + localX] != 0)
                    {
                        maxPositive = Math.Max(maxPositive, projection);
                        minPositive = Math.Min(minPositive, projection);
                    }
                    else
                    {
                        maxNegative = Math.Max(maxNegative, projection);
                        minNegative = Math.Min(minNegative, projection);
                    }
                }
            if (maxPositive < minNegative)
                output.Add(FunctionalFitProposal.Mask(Build(a, coefficientY, Midpoint(maxPositive, minNegative), invert: false)));
            if (maxNegative < minPositive)
                output.Add(FunctionalFitProposal.Mask(Build(a, coefficientY, Midpoint(maxNegative, minPositive), invert: true)));
        }
        return output.Count == 0
            ? new([], iterations, ["MaskIsNotLinearlySeparable"])
            : new(output, iterations, []);

        FunctionalExpression Build(float coefficientX, float coefficientY, float threshold, bool invert)
        {
            var eb = new ExpressionBuilder(b, context.Profile.Limits);
            ushort x = eb.X(), y = eb.Y();
            ushort xTerm = coefficientX == 1 ? x : eb.Binary(FunctionalOpcode.Multiply, x, eb.Constant(coefficientX));
            ushort yTerm = coefficientY == 1 ? y : coefficientY == -1
                ? eb.Binary(FunctionalOpcode.Subtract, eb.Constant(0), y)
                : eb.Binary(FunctionalOpcode.Multiply, y, eb.Constant(coefficientY));
            ushort axis = coefficientX == 0 ? yTerm : coefficientY == 0 ? xTerm : eb.Binary(FunctionalOpcode.Add, xTerm, yTerm);
            ushort constant = eb.Constant(threshold);
            return eb.Build(eb.Binary(FunctionalOpcode.Subtract, invert ? constant : axis, invert ? axis : constant));
        }

        static float Midpoint(float first, float second) => (float)(((double)first + second) / 2);
    }
}
