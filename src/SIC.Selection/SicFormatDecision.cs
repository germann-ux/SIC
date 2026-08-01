namespace SIC.Selection;

public enum SicFormatChoice { Sic, Png, WebP }

public sealed record SicFormatDecision(
    SicFormatChoice Choice,
    double StructuralScore,
    double LocalVariation,
    double RunRepetition,
    string Reason);
