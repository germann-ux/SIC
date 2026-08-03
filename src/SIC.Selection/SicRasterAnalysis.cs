using SIC.Rendering;

namespace SIC.Selection;

public sealed record SicRasterAnalysis(
    double StructuralScore,
    double LocalVariation,
    double RunRepetition,
    int DistinctColors,
    bool HasLinearAxisStructure,
    bool ShouldAttemptSic,
    string Reason);

/// <summary>Cheap, compilation-free structural preselector for canonical RGBA8 rasters.</summary>
public sealed class SicRasterPreselector(double attemptThreshold = 0.35)
{
    public SicRasterAnalysis Analyze(SicImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        ReadOnlySpan<byte> pixels = image.Pixels;
        long equalHorizontal = 0, horizontalPairs = 0, variations = 0, neighborPairs = 0;
        HashSet<uint> colors = [];
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
            {
                uint color = Packed(pixels, image.Width, x, y); colors.Add(color);
                if (x > 0) { horizontalPairs++; neighborPairs++; if (color == Packed(pixels, image.Width, x - 1, y)) equalHorizontal++; else variations++; }
                if (y > 0) { neighborPairs++; if (color != Packed(pixels, image.Width, x, y - 1)) variations++; }
            }
        double repetition = horizontalPairs == 0 ? 1 : (double)equalHorizontal / horizontalPairs;
        double variation = neighborPairs == 0 ? 0 : (double)variations / neighborPairs;
        double palettePenalty = Math.Min(1, colors.Count / 256d);
        double score = Math.Clamp((repetition * 0.55) + ((1 - variation) * 0.35) + ((1 - palettePenalty) * 0.10), 0, 1);
        bool hasLinearAxisStructure = HasRepeatedRows(image) || HasUniformRows(image);
        bool attempt = score >= attemptThreshold || hasLinearAxisStructure;
        return new(score, variation, repetition, colors.Count, hasLinearAxisStructure, attempt, attempt
            ? hasLinearAxisStructure && score < attemptThreshold
                ? "Raster has an axis-aligned structure supported by the exact linear-gradient pass."
                : "Structural score warrants exact SIC synthesis."
            : "Structural score predicts that exact SIC synthesis is unlikely to be competitive.");
    }

    private static bool HasRepeatedRows(SicImage image)
    {
        if (image.Width < 2) return false;
        int rowBytes = checked((int)image.Width * 4);
        ReadOnlySpan<byte> first = image.Pixels[..rowBytes];
        for (int y = 1; y < image.Height; y++)
            if (!first.SequenceEqual(image.Pixels.Slice(y * rowBytes, rowBytes))) return false;
        return true;
    }

    private static bool HasUniformRows(SicImage image)
    {
        if (image.Width < 2 || image.Height < 2) return false;
        ReadOnlySpan<byte> pixels = image.Pixels;
        for (int y = 0; y < image.Height; y++)
        {
            uint first = Packed(pixels, image.Width, 0, y);
            for (int x = 1; x < image.Width; x++)
                if (Packed(pixels, image.Width, x, y) != first) return false;
        }
        return true;
    }

    private static uint Packed(ReadOnlySpan<byte> pixels, uint width, int x, int y)
    {
        int offset = ((y * (int)width) + x) * 4;
        return (uint)(pixels[offset] << 24 | pixels[offset + 1] << 16 | pixels[offset + 2] << 8 | pixels[offset + 3]);
    }
}
