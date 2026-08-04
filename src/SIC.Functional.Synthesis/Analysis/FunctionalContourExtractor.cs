using SIC.Functional.Contracts.Geometry;

namespace SIC.Functional.Synthesis.Analysis;

public readonly record struct FunctionalContourPoint(int X, int Y);

public static class FunctionalContourExtractor
{
    public static IReadOnlyList<FunctionalContourPoint> Extract(FunctionalRegion region)
    {
        ArgumentNullException.ThrowIfNull(region);
        var result = new List<FunctionalContourPoint>();
        var mask = region.CoverageMask;
        int w = region.Bounds.Width, h = region.Bounds.Height;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            if (mask[y * w + x] != 0 && (x == 0 || y == 0 || x == w - 1 || y == h - 1 ||
                mask[y * w + x - 1] == 0 || mask[y * w + x + 1] == 0 || mask[(y - 1) * w + x] == 0 || mask[(y + 1) * w + x] == 0))
                result.Add(new(region.Bounds.X + x, region.Bounds.Y + y));
        return result;
    }
}
