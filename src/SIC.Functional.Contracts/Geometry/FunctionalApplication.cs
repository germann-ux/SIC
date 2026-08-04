using SIC.Contracts.Models;

namespace SIC.Functional.Contracts.Geometry;

public enum FunctionalApplicationMode : byte { FillMask, StrokeCurve }
public enum FunctionalFillRule : byte { NonZero, EvenOdd }

public sealed class FunctionalApplication
{
    private FunctionalApplication(FunctionalApplicationMode mode, SicColor color, float strokeWidth, FunctionalFillRule fillRule) =>
        (Mode, Color, StrokeWidth, FillRule) = (mode, color, strokeWidth, fillRule);
    public FunctionalApplicationMode Mode { get; }
    public SicColor Color { get; }
    public float StrokeWidth { get; }
    public FunctionalFillRule FillRule { get; }

    public static FunctionalApplication Create(FunctionalApplicationMode mode, SicColor color, float strokeWidth, FunctionalFillRule fillRule)
    {
        if (!float.IsFinite(strokeWidth) || strokeWidth < 0) throw new ArgumentOutOfRangeException(nameof(strokeWidth));
        if (mode == FunctionalApplicationMode.FillMask && strokeWidth != 0) throw new ArgumentException("Fill masks cannot carry stroke width.", nameof(strokeWidth));
        if (mode == FunctionalApplicationMode.StrokeCurve && strokeWidth <= 0) throw new ArgumentException("Curves require a positive stroke width.", nameof(strokeWidth));
        return new(mode, color, strokeWidth, fillRule);
    }

    public static FunctionalApplication Fill(SicColor color) => Create(FunctionalApplicationMode.FillMask, color, 0, FunctionalFillRule.NonZero);
    public static FunctionalApplication Stroke(SicColor color, float width) => Create(FunctionalApplicationMode.StrokeCurve, color, width, FunctionalFillRule.NonZero);
}
