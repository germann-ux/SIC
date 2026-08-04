using SIC.Contracts.Models;
using SIC.Functional.Contracts.Geometry;

namespace SIC.Functional.Synthesis.Analysis;

public enum FunctionalRegionColorClassification : byte
{
    MonochromeExact,
    VariableAlpha,
    VariableColorUnsupported,
    GradientCandidate
}

public sealed record FunctionalRegionAnalysis(FunctionalRegion Region,
    FunctionalRegionColorClassification ColorClassification, SicColor RepresentativeColor);

public readonly record struct FunctionalRegionMoments(long Area, double CentroidX, double CentroidY,
    double VarianceX, double VarianceY, double CovarianceXY)
{
    public static FunctionalRegionMoments Calculate(FunctionalRegion region)
    {
        ArgumentNullException.ThrowIfNull(region);
        var mask = region.CoverageMask;
        double sumX = 0, sumY = 0, sumXX = 0, sumYY = 0, sumXY = 0;
        long area = 0;
        for (int localY = 0; localY < region.Bounds.Height; localY++)
            for (int localX = 0; localX < region.Bounds.Width; localX++)
            {
                if (mask[localY * region.Bounds.Width + localX] == 0) continue;
                double x = region.Bounds.X + localX + 0.5;
                double y = region.Bounds.Y + localY + 0.5;
                area++;
                sumX += x;
                sumY += y;
                sumXX += x * x;
                sumYY += y * y;
                sumXY += x * y;
            }
        if (area == 0) throw new ArgumentException("A region must contain covered pixels.", nameof(region));
        double centroidX = sumX / area, centroidY = sumY / area;
        return new(area, centroidX, centroidY,
            Math.Max(0, sumXX / area - centroidX * centroidX),
            Math.Max(0, sumYY / area - centroidY * centroidY),
            sumXY / area - centroidX * centroidY);
    }
}
