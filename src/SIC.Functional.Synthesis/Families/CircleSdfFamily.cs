using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class CircleSdfFamily : IFunctionalFamily
{
    public string Name => "circle-sdf-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var b = context.Region.Bounds;
        var nodes = new List<FunctionalNode>
        {
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: b.X + b.Width / 2f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: b.Y + b.Height / 2f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: Math.Min(b.Width, b.Height) / 2f),
            new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,2,3,4])
        };
        var expression = FunctionalExpression.CreateValidated(nodes, [], 5, FunctionalValueType.Scalar, b, context.Profile.Limits);
        return new([expression], 1, []);
    }
}
