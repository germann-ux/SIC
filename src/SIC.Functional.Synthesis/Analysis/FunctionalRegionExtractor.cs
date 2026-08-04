using SIC.Functional.Contracts.Geometry;
using SIC.Contracts.Models;

namespace SIC.Functional.Synthesis.Analysis;

public sealed class FunctionalRegionExtractor
{
    public IReadOnlyList<FunctionalRegion> Extract(FunctionalRasterSnapshot source, int maximumRegions)
        => ExtractAnalyzed(source, maximumRegions).Select(analysis => analysis.Region).ToArray();

    public IReadOnlyList<FunctionalRegionAnalysis> ExtractAnalyzed(FunctionalRasterSnapshot source, int maximumRegions)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (maximumRegions <= 0) throw new ArgumentOutOfRangeException(nameof(maximumRegions));
        int width = checked((int)source.Width), height = checked((int)source.Height);
        var visited = new bool[checked(width * height)];
        var regions = new List<FunctionalRegionAnalysis>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int start = y * width + x;
                if (visited[start] || source.Pixels[start * 4 + 3] == 0) continue;
                if (regions.Count == maximumRegions) return regions;
                var pixels = new List<int>();
                var queue = new Queue<int>(); queue.Enqueue(start); visited[start] = true;
                int minX = x, minY = y, maxX = x, maxY = y;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue(), px = current % width, py = current / width;
                    pixels.Add(current); minX = Math.Min(minX, px); minY = Math.Min(minY, py); maxX = Math.Max(maxX, px); maxY = Math.Max(maxY, py);
                    Add(px - 1, py); Add(px, py - 1); Add(px + 1, py); Add(px, py + 1);
                }
                var bounds = new FunctionalBounds(minX, minY, maxX - minX + 1, maxY - minY + 1);
                var mask = new byte[checked(bounds.Width * bounds.Height)];
                foreach (int pixel in pixels) mask[((pixel / width - minY) * bounds.Width) + pixel % width - minX] = 255;
                var region = FunctionalRegion.Create($"r{regions.Count:D3}-{minX}-{minY}-{bounds.Width}-{bounds.Height}", bounds, mask);
                regions.Add(AnalyzeColor(source, region, pixels, width));

                void Add(int nx, int ny)
                {
                    if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) return;
                    int next = ny * width + nx;
                    if (visited[next] || source.Pixels[next * 4 + 3] == 0) return;
                    visited[next] = true; queue.Enqueue(next);
                }
            }
        return regions;
    }

    private static FunctionalRegionAnalysis AnalyzeColor(FunctionalRasterSnapshot source, FunctionalRegion region,
        IReadOnlyList<int> pixels, int canvasWidth)
    {
        int firstIndex = checked(pixels[0] * 4);
        var first = new SicColor(source.Pixels[firstIndex], source.Pixels[firstIndex + 1],
            source.Pixels[firstIndex + 2], source.Pixels[firstIndex + 3]);
        bool sameRgb = true, sameAlpha = true;
        foreach (int pixel in pixels)
        {
            int index = checked(pixel * 4);
            sameRgb &= source.Pixels[index] == first.Red && source.Pixels[index + 1] == first.Green &&
                source.Pixels[index + 2] == first.Blue;
            sameAlpha &= source.Pixels[index + 3] == first.Alpha;
        }
        FunctionalRegionColorClassification classification = sameRgb
            ? sameAlpha ? FunctionalRegionColorClassification.MonochromeExact : FunctionalRegionColorClassification.VariableAlpha
            : sameAlpha && LooksLikeAxisGradient(source, region, canvasWidth)
                ? FunctionalRegionColorClassification.GradientCandidate
                : FunctionalRegionColorClassification.VariableColorUnsupported;
        return new(region, classification, first);
    }

    private static bool LooksLikeAxisGradient(FunctionalRasterSnapshot source, FunctionalRegion region, int canvasWidth)
    {
        bool ColumnsAreUniform()
        {
            for (int localX = 0; localX < region.Bounds.Width; localX++)
            {
                (byte R, byte G, byte B)? expected = null;
                for (int localY = 0; localY < region.Bounds.Height; localY++)
                {
                    if (region.CoverageMask[localY * region.Bounds.Width + localX] == 0) continue;
                    int index = checked((((region.Bounds.Y + localY) * canvasWidth) + region.Bounds.X + localX) * 4);
                    var current = (source.Pixels[index], source.Pixels[index + 1], source.Pixels[index + 2]);
                    if (expected is not null && current != expected.Value) return false;
                    expected = current;
                }
            }
            return true;
        }

        bool RowsAreUniform()
        {
            for (int localY = 0; localY < region.Bounds.Height; localY++)
            {
                (byte R, byte G, byte B)? expected = null;
                for (int localX = 0; localX < region.Bounds.Width; localX++)
                {
                    if (region.CoverageMask[localY * region.Bounds.Width + localX] == 0) continue;
                    int index = checked((((region.Bounds.Y + localY) * canvasWidth) + region.Bounds.X + localX) * 4);
                    var current = (source.Pixels[index], source.Pixels[index + 1], source.Pixels[index + 2]);
                    if (expected is not null && current != expected.Value) return false;
                    expected = current;
                }
            }
            return true;
        }

        return ColumnsAreUniform() || RowsAreUniform();
    }
}
