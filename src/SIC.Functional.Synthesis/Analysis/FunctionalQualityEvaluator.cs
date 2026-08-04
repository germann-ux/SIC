using SIC.Functional.Contracts.Results;
using SIC.Functional.Contracts.Geometry;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Analysis;

public static class FunctionalQualityEvaluator
{
    public static FunctionalErrorVector Compare(FunctionalRasterSnapshot expected, SicImage actual)
        => CompareCore(expected, actual, null);

    public static FunctionalErrorVector CompareRegion(FunctionalRasterSnapshot expected, SicImage actual, FunctionalRegion region)
        => CompareCore(expected, actual, region);

    private static FunctionalErrorVector CompareCore(FunctionalRasterSnapshot expected, SicImage actual, FunctionalRegion? region)
    {
        ArgumentNullException.ThrowIfNull(expected); ArgumentNullException.ThrowIfNull(actual);
        if (expected.Width != actual.Width || expected.Height != actual.Height) throw new ArgumentException("Raster dimensions must match.", nameof(actual));
        long different = 0, absolute = 0, coverage = 0, boundary = 0; byte maximum = 0;
        int pixels = checked((int)(expected.Width * expected.Height));
        for (int p = 0; p < pixels; p++)
        {
            bool differs = false;
            for (int channel = 0; channel < 4; channel++)
            {
                int x = p % (int)expected.Width, y = p / (int)expected.Width;
                bool inRegion = region is null || (x >= region.Bounds.X && y >= region.Bounds.Y && x < region.Bounds.X + region.Bounds.Width && y < region.Bounds.Y + region.Bounds.Height && region.CoverageMask[(y - region.Bounds.Y) * region.Bounds.Width + x - region.Bounds.X] != 0);
                byte expectedValue = inRegion ? expected.Pixels[p * 4 + channel] : (byte)0;
                int delta = Math.Abs(expectedValue - actual.Pixels[p * 4 + channel]);
                absolute += delta; maximum = Math.Max(maximum, (byte)delta); differs |= delta != 0;
            }
            if (differs) different++;
            int alphaX = p % (int)expected.Width, alphaY = p / (int)expected.Width;
            bool expectedCoverage = region is null || (alphaX >= region.Bounds.X && alphaY >= region.Bounds.Y && alphaX < region.Bounds.X + region.Bounds.Width && alphaY < region.Bounds.Y + region.Bounds.Height && region.CoverageMask[(alphaY - region.Bounds.Y) * region.Bounds.Width + alphaX - region.Bounds.X] != 0);
            coverage += Math.Abs((expectedCoverage ? expected.Pixels[p * 4 + 3] : 0) - actual.Pixels[p * 4 + 3]);
            bool expectedOpaque = expectedCoverage && expected.Pixels[p * 4 + 3] != 0;
            bool actualOpaque = actual.Pixels[p * 4 + 3] != 0;
            if (differs && expectedOpaque != actualOpaque) boundary++;
        }
        return new(different, pixels == 0 ? 0 : (double)different / pixels, pixels == 0 ? 0 : (double)absolute / (pixels * 4),
            maximum, pixels == 0 ? 0 : (double)coverage / (pixels * 255), pixels == 0 ? 0 : (double)boundary / pixels);
    }
}
