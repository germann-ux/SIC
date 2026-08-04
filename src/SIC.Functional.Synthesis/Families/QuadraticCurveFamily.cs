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
        var eb = new ExpressionBuilder(b, context.Profile.Limits);
        ushort dx = eb.Binary(FunctionalOpcode.Subtract, eb.X(), eb.Constant(b.X + b.Width / 2f));
        ushort dy = eb.Binary(FunctionalOpcode.Subtract, eb.Y(), eb.Constant(b.Y + b.Height / 2f));
        ushort dx2 = eb.Binary(FunctionalOpcode.Multiply, dx, dx);
        ushort dy2 = eb.Binary(FunctionalOpcode.Multiply, dy, dy);
        ushort sx = eb.Constant(4f / (b.Width * b.Width));
        ushort sy = eb.Constant(4f / (b.Height * b.Height));
        ushort xTerm = eb.Binary(FunctionalOpcode.Multiply, dx2, sx);
        ushort yTerm = eb.Binary(FunctionalOpcode.Multiply, dy2, sy);
        ushort sum = eb.Binary(FunctionalOpcode.Add, xTerm, yTerm);
        ushort root = eb.Binary(FunctionalOpcode.Subtract, sum, eb.Constant(1));
        return new([eb.Build(root)], 1, []);
    }
}
