using SIC.Functional.Core;

namespace SIC.Functional.Rendering;

public readonly record struct FunctionalClippedBounds(int Left, int Top, int Right, int Bottom)
{
    public int Width => Math.Max(0, Right - Left);
    public int Height => Math.Max(0, Bottom - Top);
}

public static class FunctionalRenderWorkEstimator
{
    public static ulong EstimateMask(uint canvasWidth, uint canvasHeight, CompiledFunctionalExpression expression,
        FunctionalCoveragePolicy coverage, out FunctionalClippedBounds clippedBounds)
    {
        ArgumentNullException.ThrowIfNull(expression);
        int samplesPerPixel = SamplesPerPixel(coverage);
        clippedBounds = Clip(canvasWidth, canvasHeight, expression);
        return checked((ulong)clippedBounds.Width * (ulong)clippedBounds.Height *
            (ulong)samplesPerPixel * (ulong)expression.NodeCount);
    }

    public static ulong EstimateCurve(uint canvasWidth, uint canvasHeight, CompiledFunctionalExpression expression,
        FunctionalCoveragePolicy coverage, int subdivisions, out FunctionalClippedBounds clippedBounds)
    {
        ArgumentNullException.ThrowIfNull(expression);
        if (subdivisions is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(subdivisions));
        int samplesPerPixel = SamplesPerPixel(coverage);
        clippedBounds = Clip(canvasWidth, canvasHeight, expression);
        ulong pointEvaluation = checked((ulong)expression.NodeCount * (ulong)(subdivisions + 1));
        ulong distanceEvaluation = checked((ulong)clippedBounds.Width * (ulong)clippedBounds.Height *
            (ulong)samplesPerPixel * (ulong)subdivisions);
        return checked(pointEvaluation + distanceEvaluation);
    }

    public static int SamplesPerPixel(FunctionalCoveragePolicy coverage) => coverage switch
    {
        FunctionalCoveragePolicy.BinaryPixelCenter => 1,
        FunctionalCoveragePolicy.FixedFourSamples => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(coverage))
    };

    public static void EnsureWithinCompiledLimit(CompiledFunctionalExpression expression, ulong staticUnits)
    {
        ArgumentNullException.ThrowIfNull(expression);
        if (staticUnits > expression.MaximumRenderWork)
            throw new InvalidOperationException("The render exceeds its validated work limit.");
    }

    private static FunctionalClippedBounds Clip(uint canvasWidth, uint canvasHeight,
        CompiledFunctionalExpression expression)
    {
        int width = checked((int)canvasWidth), height = checked((int)canvasHeight);
        var bounds = expression.EvaluationBounds;
        int left = Math.Max(0, bounds.X);
        int top = Math.Max(0, bounds.Y);
        int right = Math.Min(width, checked(bounds.X + bounds.Width));
        int bottom = Math.Min(height, checked(bounds.Y + bounds.Height));
        return new(left, top, Math.Max(left, right), Math.Max(top, bottom));
    }
}
