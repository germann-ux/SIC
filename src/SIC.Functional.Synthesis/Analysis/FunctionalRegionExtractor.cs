using SIC.Functional.Contracts.Geometry;

namespace SIC.Functional.Synthesis.Analysis;

public sealed class FunctionalRegionExtractor
{
    public IReadOnlyList<FunctionalRegion> Extract(FunctionalRasterSnapshot source, int maximumRegions)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (maximumRegions <= 0) throw new ArgumentOutOfRangeException(nameof(maximumRegions));
        int width = checked((int)source.Width), height = checked((int)source.Height);
        int minX = width, minY = height, maxX = -1, maxY = -1;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (source.Pixels[((y * width + x) * 4) + 3] != 0)
            {
                minX = Math.Min(minX, x); minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
            }
        if (maxX < 0) return Array.Empty<FunctionalRegion>();
        var bounds = new FunctionalBounds(minX, minY, maxX - minX + 1, maxY - minY + 1);
        var mask = new byte[checked(bounds.Width * bounds.Height)];
        for (int y = 0; y < bounds.Height; y++)
        for (int x = 0; x < bounds.Width; x++)
            mask[y * bounds.Width + x] = source.Pixels[((((y + minY) * width) + x + minX) * 4) + 3] == 0 ? (byte)0 : (byte)255;
        return [FunctionalRegion.Create($"r000-{minX}-{minY}-{bounds.Width}-{bounds.Height}", bounds, mask)];
    }
}
