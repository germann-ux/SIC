using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class SegmentSdfFamily : IFunctionalFamily
{
    public string Name => "segment-sdf-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var contour = context.Contour;
        if (contour.Count < 2) return new([], 1, ["DegenerateContour"]);
        double theta = .5 * Math.Atan2(2 * context.Moments.CovarianceXY,
            context.Moments.VarianceX - context.Moments.VarianceY);
        float ux = (float)Math.Cos(theta), uy = (float)Math.Sin(theta);
        float cx = (float)context.Moments.CentroidX, cy = (float)context.Moments.CentroidY;
        float minimum = float.PositiveInfinity, maximum = float.NegativeInfinity, radius = .5f;
        foreach (var point in contour)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            float px = point.X + .5f - cx, py = point.Y + .5f - cy;
            float projection = px * ux + py * uy;
            minimum = Math.Min(minimum, projection); maximum = Math.Max(maximum, projection);
            radius = Math.Max(radius, Math.Abs(-px * uy + py * ux) + .5f);
        }
        float ax = cx + ux * minimum, ay = cy + uy * minimum;
        float bx = cx + ux * maximum, by = cy + uy * maximum;
        if (!float.IsFinite(ax + ay + bx + by + radius) || maximum - minimum < .25f)
            return new([], 1, ["DegenerateSegment"]);
        FunctionalNode[] nodes = [
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: ax), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: ay),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: bx), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: by),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: radius),
            new(FunctionalOpcode.SegmentSdf, FunctionalValueType.Scalar, [0,1,2,3,4,5,6])];
        var proposals = new List<FunctionalFitProposal>
        {
            FunctionalFitProposal.Mask(FunctionalExpression.CreateValidated(nodes, [], 7,
                FunctionalValueType.Scalar, context.Region.Bounds, context.Profile.Limits))
        };
        if (context.Profile.EnableParametricCurves)
        {
            var eb = new ExpressionBuilder(context.Region.Bounds, context.Profile.Limits);
            ushort t = eb.T();
            ushort x = eb.Binary(FunctionalOpcode.Add, eb.Constant(ax),
                eb.Binary(FunctionalOpcode.Multiply, t, eb.Constant(bx - ax)));
            ushort y = eb.Binary(FunctionalOpcode.Add, eb.Constant(ay),
                eb.Binary(FunctionalOpcode.Multiply, t, eb.Constant(by - ay)));
            proposals.Add(FunctionalFitProposal.Curve(eb.Build(eb.Vec2(x, y), FunctionalValueType.Vec2),
                radius * 2, 1));
        }
        return new(proposals, contour.Count, []);
    }
}
