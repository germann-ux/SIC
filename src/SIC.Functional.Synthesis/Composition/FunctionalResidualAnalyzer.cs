using SIC.Functional.Contracts.Geometry;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Composition;

public sealed record FunctionalResidualSummary(int FalseNegativePixels, int FalsePositivePixels)
{
    public int DifferentPixels => checked(FalseNegativePixels + FalsePositivePixels);
}

public static class FunctionalResidualAnalyzer
{
    public static FunctionalResidualSummary Analyze(FunctionalRegion expected, SicImage actual)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);
        int falseNegative = 0, falsePositive = 0;
        for (int localY = 0; localY < expected.Bounds.Height; localY++)
            for (int localX = 0; localX < expected.Bounds.Width; localX++)
            {
                int x = expected.Bounds.X + localX, y = expected.Bounds.Y + localY;
                bool target = expected.CoverageMask[localY * expected.Bounds.Width + localX] != 0;
                int index = checked(((y * (int)actual.Width) + x) * 4);
                bool rendered = actual.Pixels[index + 3] != 0;
                if (target && !rendered) falseNegative++;
                if (!target && rendered) falsePositive++;
            }
        return new(falseNegative, falsePositive);
    }
}
