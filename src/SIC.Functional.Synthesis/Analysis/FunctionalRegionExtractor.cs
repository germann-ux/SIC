using SIC.Functional.Contracts.Geometry;

namespace SIC.Functional.Synthesis.Analysis;

public sealed class FunctionalRegionExtractor
{
    public IReadOnlyList<FunctionalRegion> Extract(FunctionalRasterSnapshot source, int maximumRegions)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (maximumRegions <= 0) throw new ArgumentOutOfRangeException(nameof(maximumRegions));
        int width = checked((int)source.Width), height = checked((int)source.Height);
        var visited = new bool[checked(width * height)];
        var regions = new List<FunctionalRegion>();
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
            regions.Add(FunctionalRegion.Create($"r{regions.Count:D3}-{minX}-{minY}-{bounds.Width}-{bounds.Height}", bounds, mask));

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
}
