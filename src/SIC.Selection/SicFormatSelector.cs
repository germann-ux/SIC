using SIC.Rendering;

namespace SIC.Selection;

public sealed class SicFormatSelector
{
    public SicFormatDecision Select(SicImage image, bool requiresExact = true, bool webPAvailable = true)
    {
        ArgumentNullException.ThrowIfNull(image);
        ReadOnlySpan<byte> pixels = image.Pixels;
        long equalHorizontal = 0, horizontalPairs = 0, variations = 0, neighborPairs = 0;
        HashSet<uint> colors = new();
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                uint color = Packed(pixels, image.Width, x, y); colors.Add(color);
                if (x > 0) { horizontalPairs++; neighborPairs++; if (color == Packed(pixels, image.Width, x - 1, y)) equalHorizontal++; else variations++; }
                if (y > 0) { neighborPairs++; if (color != Packed(pixels, image.Width, x, y - 1)) variations++; }
            }
        }
        double repetition = horizontalPairs == 0 ? 1 : (double)equalHorizontal / horizontalPairs;
        double variation = neighborPairs == 0 ? 0 : (double)variations / neighborPairs;
        double palettePenalty = Math.Min(1, colors.Count / 256d);
        double score = Math.Clamp((repetition * 0.55) + ((1 - variation) * 0.35) + ((1 - palettePenalty) * 0.10), 0, 1);
        if (score >= 0.72) return new(SicFormatChoice.Sic, score, variation, repetition, "Large uniform runs and low local variation favor structural SIC encoding.");
        if (requiresExact || !webPAvailable) return new(SicFormatChoice.Png, score, variation, repetition, "Exact raster preservation or unavailable WebP favors PNG.");
        return new(SicFormatChoice.WebP, score, variation, repetition, "High local variation is better handled by a conventional raster codec.");
    }

    private static uint Packed(ReadOnlySpan<byte> pixels, uint width, int x, int y)
    {
        int offset = ((y * (int)width) + x) * 4;
        return (uint)(pixels[offset] << 24 | pixels[offset + 1] << 16 | pixels[offset + 2] << 8 | pixels[offset + 3]);
    }
}
