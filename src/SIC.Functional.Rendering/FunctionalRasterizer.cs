using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Core;
using SIC.Rendering;

namespace SIC.Functional.Rendering;

public sealed class FunctionalRasterizer
{
    public SicImage RasterizeMask(uint canvasWidth, uint canvasHeight, CompiledFunctionalExpression expression,
        FunctionalApplication application, FunctionalCoveragePolicy coverage, FunctionalRenderWorkCounter counter)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(counter);
        if (coverage != FunctionalCoveragePolicy.BinaryPixelCenter) throw new ArgumentOutOfRangeException(nameof(coverage));

        var image = new SicImage(canvasWidth, canvasHeight);
        var bounds = expression.EvaluationBounds;
        int left = Math.Max(0, bounds.X);
        int top = Math.Max(0, bounds.Y);
        int right = Math.Min(checked((int)canvasWidth), checked(bounds.X + bounds.Width));
        int bottom = Math.Min(checked((int)canvasHeight), checked(bounds.Y + bounds.Height));
        ulong samples = (ulong)Math.Max(0, right - left) * (ulong)Math.Max(0, bottom - top);
        ulong staticUnits = checked(samples * (ulong)expression.NodeCount);
        if (staticUnits > expression.MaximumRenderWork) throw new InvalidOperationException("The render exceeds its validated work limit.");

        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
        {
            var result = FunctionalEvaluator.Evaluate(expression, x + 0.5f, y + 0.5f);
            counter.Charge(expression.NodeCount);
            if (result.Value <= 0f) image.BlendPixel(x, y, application.Color);
        }
        if (counter.DynamicUnits > staticUnits) throw new InvalidOperationException("Dynamic work exceeded the static estimate.");
        return image;
    }
}
