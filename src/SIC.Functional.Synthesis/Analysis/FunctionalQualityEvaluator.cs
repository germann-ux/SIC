using SIC.Functional.Contracts.Results;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Analysis;

public static class FunctionalQualityEvaluator
{
    public static FunctionalErrorVector Compare(FunctionalRasterSnapshot expected, SicImage actual)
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
                int delta = Math.Abs(expected.Pixels[p * 4 + channel] - actual.Pixels[p * 4 + channel]);
                absolute += delta; maximum = Math.Max(maximum, (byte)delta); differs |= delta != 0;
            }
            if (differs) different++;
            coverage += Math.Abs(expected.Pixels[p * 4 + 3] - actual.Pixels[p * 4 + 3]);
            int x = p % (int)expected.Width, y = p / (int)expected.Width;
            if ((x == 0 || y == 0 || x + 1 == (int)expected.Width || y + 1 == (int)expected.Height) && differs) boundary++;
        }
        return new(different, pixels == 0 ? 0 : (double)different / pixels, pixels == 0 ? 0 : (double)absolute / (pixels * 4),
            maximum, pixels == 0 ? 0 : (double)coverage / (pixels * 255), pixels == 0 ? 0 : (double)boundary / pixels);
    }
}
