namespace SIC.Selection;

public enum SicFormatChoice { Sic, Png, WebP }

public sealed record SicFormatDecision(
    SicFormatChoice Choice,
    double StructuralScore,
    double LocalVariation,
    double RunRepetition,
    string Reason,
    int? PngBytes = null,
    int? WebPBytes = null,
    int? SicBytes = null,
    string? SicStrategy = null);
