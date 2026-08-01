using SIC.Compiler;
using SIC.Rendering;

namespace SIC.Selection;

public sealed class SicFormatSelector
{
    public SicFormatDecision Select(byte[] png, byte[]? losslessWebP = null)
    {
        ArgumentNullException.ThrowIfNull(png);
        SicPngDecoder decoder = new();
        SicImage image = decoder.Decode(png);
        ImageFeatures features = Measure(image);
        SicCompilationResult compilation = new SicPngCompiler().Compile(png, requireSmallerThanSource: false);
        int sicBytes = compilation.SerializedBytes?.Length ?? int.MaxValue;

        if (sicBytes < png.Length && (losslessWebP is null || sicBytes < losslessWebP.Length))
            return Decision(SicFormatChoice.Sic, features,
                $"Measured SIC candidate '{compilation.Strategy}' is the smallest exact representation.",
                png.Length, losslessWebP?.Length, sicBytes, compilation.Strategy);
        if (losslessWebP is not null && losslessWebP.Length < png.Length)
            return Decision(SicFormatChoice.WebP, features,
                "Measured lossless WebP baseline is smaller than both PNG and the exact SIC candidate.",
                png.Length, losslessWebP.Length, sicBytes, compilation.Strategy);
        return Decision(SicFormatChoice.Png, features,
            "PNG is no larger than the exact SIC candidate and no smaller lossless WebP baseline was supplied.",
            png.Length, losslessWebP?.Length, sicBytes, compilation.Strategy);
    }

    public SicFormatDecision Select(SicImage image, bool requiresExact = true, bool webPAvailable = true)
    {
        ArgumentNullException.ThrowIfNull(image);
        ImageFeatures features = Measure(image);
        if (features.Score >= 0.72)
            return Decision(SicFormatChoice.Sic, features,
                "Structural preselection only: measure serialized candidates before making a storage decision.");
        if (requiresExact || !webPAvailable)
            return Decision(SicFormatChoice.Png, features, "Structural preselection favors exact raster PNG.");
        return Decision(SicFormatChoice.WebP, features, "Structural preselection favors a conventional raster codec.");
    }

    private static ImageFeatures Measure(SicImage image)
    {
        ReadOnlySpan<byte> pixels = image.Pixels;
        long equalHorizontal = 0, horizontalPairs = 0, variations = 0, neighborPairs = 0;
        HashSet<uint> colors = new();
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
        return new(score, variation, repetition);
    }

    private static SicFormatDecision Decision(SicFormatChoice choice, ImageFeatures features, string reason,
        int? pngBytes = null, int? webPBytes = null, int? sicBytes = null, string? strategy = null) =>
        new(choice, features.Score, features.Variation, features.Repetition, reason, pngBytes, webPBytes, sicBytes, strategy);

    private static uint Packed(ReadOnlySpan<byte> pixels, uint width, int x, int y)
    {
        int offset = ((y * (int)width) + x) * 4;
        return (uint)(pixels[offset] << 24 | pixels[offset + 1] << 16 | pixels[offset + 2] << 8 | pixels[offset + 3]);
    }

    private readonly record struct ImageFeatures(double Score, double Variation, double Repetition);
}
