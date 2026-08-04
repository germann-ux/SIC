using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class LineFamily : IFunctionalFamily
{
    public string Name => "line-implicit-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var b = context.Region.Bounds;
        var output = new List<FunctionalExpression>(4);
        foreach ((bool xAxis, float threshold, bool invert) in new[] { (true, (float)b.X + b.Width, false), (true, (float)b.X, true), (false, (float)b.Y + b.Height, false), (false, (float)b.Y, true) })
        {
            var eb = new ExpressionBuilder(b, context.Profile.Limits);
            ushort coordinate = xAxis ? eb.X() : eb.Y(), constant = eb.Constant(threshold);
            output.Add(eb.Build(eb.Binary(FunctionalOpcode.Subtract, invert ? constant : coordinate, invert ? coordinate : constant)));
        }
        return new(output, output.Count, []);
    }
}
