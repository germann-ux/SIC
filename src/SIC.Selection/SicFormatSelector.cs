using SIC.Compiler;
using SIC.Rendering;

namespace SIC.Selection;

public sealed class SicFormatSelector
{
    private readonly SicRasterPreselector _preselector = new();
    private readonly SicFormatArbiter _arbiter = new();

    public SicFormatDecision Select(byte[] png, byte[]? losslessWebP = null)
    {
        ArgumentNullException.ThrowIfNull(png);
        SicPngDecoder decoder = new();
        SicImage image = decoder.Decode(png);
        SicRasterAnalysis features = _preselector.Analyze(image);
        if (!features.ShouldAttemptSic)
            return Decision(_arbiter.Decide(png.Length, losslessWebP?.Length, null), features,
                $"{features.Reason} Exact SIC compilation was skipped.", png.Length, losslessWebP?.Length);
        SicCompilationResult compilation = new SicPngCompiler().Compile(png, requireSmallerThanSource: false);
        int sicBytes = compilation.SerializedBytes?.Length ?? int.MaxValue;
        SicFormatChoice choice = _arbiter.Decide(png.Length, losslessWebP?.Length, sicBytes);

        if (choice == SicFormatChoice.Sic)
            return Decision(choice, features,
                $"Measured SIC candidate '{compilation.Strategy}' is the smallest exact representation.",
                png.Length, losslessWebP?.Length, sicBytes, compilation.Strategy);
        if (choice == SicFormatChoice.WebP)
            return Decision(choice, features,
                "Measured lossless WebP baseline is smaller than both PNG and the exact SIC candidate.",
                png.Length, losslessWebP!.Length, sicBytes, compilation.Strategy);
        return Decision(SicFormatChoice.Png, features,
            "PNG is no larger than the exact SIC candidate and no smaller lossless WebP baseline was supplied.",
            png.Length, losslessWebP?.Length, sicBytes, compilation.Strategy);
    }

    public SicFormatDecision Select(SicImage image, bool requiresExact = true, bool webPAvailable = true)
    {
        ArgumentNullException.ThrowIfNull(image);
        SicRasterAnalysis features = _preselector.Analyze(image);
        if (features.StructuralScore >= 0.72)
            return Decision(SicFormatChoice.Sic, features,
                "Structural preselection only: measure serialized candidates before making a storage decision.");
        if (requiresExact || !webPAvailable)
            return Decision(SicFormatChoice.Png, features, "Structural preselection favors exact raster PNG.");
        return Decision(SicFormatChoice.WebP, features, "Structural preselection favors a conventional raster codec.");
    }

    private static SicFormatDecision Decision(SicFormatChoice choice, SicRasterAnalysis features, string reason,
        int? pngBytes = null, int? webPBytes = null, int? sicBytes = null, string? strategy = null) =>
        new(choice, features.StructuralScore, features.LocalVariation, features.RunRepetition, reason, pngBytes, webPBytes, sicBytes, strategy);
}
