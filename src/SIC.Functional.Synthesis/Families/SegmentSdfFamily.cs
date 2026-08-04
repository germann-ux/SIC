using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class SegmentSdfFamily : IFunctionalFamily
{
    public string Name => "segment-sdf-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var contour = Analysis.FunctionalContourExtractor.Extract(context.Region);
        if (contour.Count < 2) return new([], 1, ["DegenerateContour"]);
        var first = contour[0];
        var last = contour.OrderByDescending(point => SquaredDistance(first, point)).First();
        const float radius = 0.5f;
        FunctionalNode[] nodes = [
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: first.X + .5f), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: first.Y + .5f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: last.X + .5f), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: last.Y + .5f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: radius),
            new(FunctionalOpcode.SegmentSdf, FunctionalValueType.Scalar, [0,1,2,3,4,5,6])];
        return new([FunctionalExpression.CreateValidated(nodes, [], 7, FunctionalValueType.Scalar, context.Region.Bounds, context.Profile.Limits)], 1, []);
    }

    private static long SquaredDistance(Analysis.FunctionalContourPoint a, Analysis.FunctionalContourPoint b) =>
        checked((long)(a.X - b.X) * (a.X - b.X) + (long)(a.Y - b.Y) * (a.Y - b.Y));
}
