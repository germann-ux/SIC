using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class RectangleSdfFamily : IFunctionalFamily
{
    public string Name => "rectangle-sdf-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var b = context.Region.Bounds;
        if (context.Region.CoverageMask.IndexOf((byte)0) < 0)
            return new([], 1, ["PreferExactFillRect"]);
        FunctionalNode[] nodes = [
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: b.X + b.Width / 2f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: b.Y + b.Height / 2f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: b.Width / 2f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: b.Height / 2f),
            new(FunctionalOpcode.RectangleSdf, FunctionalValueType.Scalar, [0,1,2,3,4,5])];
        return new([FunctionalFitProposal.Mask(FunctionalExpression.CreateValidated(nodes, [], 6,
            FunctionalValueType.Scalar, b, context.Profile.Limits))], 1, []);
    }
}
