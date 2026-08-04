using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Families;

public sealed class CircleSdfFamily : IFunctionalFamily
{
    public string Name => "circle-sdf-v1";
    public FunctionalFitResult Fit(FunctionalFitContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var b = context.Region.Bounds;
        var centers = new List<(float X, float Y)>
        {
            ((float)(b.X + b.Width / 2d), (float)(b.Y + b.Height / 2d)),
            ((float)context.Moments.CentroidX, (float)context.Moments.CentroidY)
        };
        if (b.Width >= b.Height * 1.25f)
        {
            centers.Add((b.X + b.Height / 2f, b.Y + b.Height / 2f));
            centers.Add((b.X + b.Width - b.Height / 2f, b.Y + b.Height / 2f));
        }
        if (b.Height >= b.Width * 1.25f)
        {
            centers.Add((b.X + b.Width / 2f, b.Y + b.Width / 2f));
            centers.Add((b.X + b.Width / 2f, b.Y + b.Height - b.Width / 2f));
        }
        var proposals = new List<FunctionalFitProposal>();
        var seen = new HashSet<(float Cx, float Cy, float Radius)>();
        int iterations = 0;
        foreach ((float cx, float cy) in centers)
        {
            float boundingRadius = Math.Min(b.Width, b.Height) / 2f;
            float areaRadius = MathF.Sqrt((float)(context.Moments.Area / Math.PI));
            foreach (float radius in new[] { boundingRadius, areaRadius })
                Add(cx, cy, radius);

            int centerX = Math.Clamp((int)MathF.Floor(cx) - b.X, 0, b.Width - 1);
            int centerY = Math.Clamp((int)MathF.Floor(cy) - b.Y, 0, b.Height - 1);
            if (context.Region.CoverageMask[centerY * b.Width + centerX] == 0)
            {
                float maximumEmpty = 0, minimumCovered = float.PositiveInfinity;
                var centralHole = CentralEmptyComponent(context.Region, centerX, centerY);
                for (int localY = 0; localY < b.Height; localY++)
                    for (int localX = 0; localX < b.Width; localX++)
                    {
                        float dx = b.X + localX + .5f - cx, dy = b.Y + localY + .5f - cy;
                        float distance = MathF.Sqrt(dx * dx + dy * dy);
                        if (centralHole[localY * b.Width + localX])
                            maximumEmpty = Math.Max(maximumEmpty, distance);
                        else if (context.Region.CoverageMask[localY * b.Width + localX] != 0)
                            minimumCovered = Math.Min(minimumCovered, distance);
                    }
                if (float.IsFinite(minimumCovered) && maximumEmpty < minimumCovered)
                    Add(cx, cy, (maximumEmpty + minimumCovered) / 2f);
            }
        }
        return proposals.Count == 0 ? new([], iterations, ["DegenerateCircle"])
            : new(proposals, iterations, []);

        void Add(float cx, float cy, float radius)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            if (iterations >= context.IterationBudget || !float.IsFinite(radius) || radius <= 0 || !seen.Add((cx, cy, radius))) return;
            iterations++;
            FunctionalNode[] nodes = [
                new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
                new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: cx),
                new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: cy),
                new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: radius),
                new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,2,3,4])];
            proposals.Add(FunctionalFitProposal.Mask(FunctionalExpression.CreateValidated(nodes, [], 5,
                FunctionalValueType.Scalar, b, context.Profile.Limits)));
        }
    }

    private static bool[] CentralEmptyComponent(Contracts.Geometry.FunctionalRegion region,
        int centerX, int centerY)
    {
        int width = region.Bounds.Width, height = region.Bounds.Height;
        var result = new bool[checked(width * height)];
        var queue = new Queue<int>();
        int start = centerY * width + centerX;
        result[start] = true;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            int current = queue.Dequeue(), x = current % width, y = current / width;
            Add(x - 1, y); Add(x + 1, y); Add(x, y - 1); Add(x, y + 1);
        }
        return result;

        void Add(int x, int y)
        {
            if ((uint)x >= (uint)width || (uint)y >= (uint)height) return;
            int index = y * width + x;
            if (result[index] || region.CoverageMask[index] != 0) return;
            result[index] = true;
            queue.Enqueue(index);
        }
    }
}
