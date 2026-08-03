using SIC.Contracts.Models;

namespace SIC.Functional.Contracts.Geometry;

public enum FunctionalApplicationMode : byte { FillMask }

public sealed class FunctionalApplication
{
    private FunctionalApplication(SicColor color) => Color = color;
    public FunctionalApplicationMode Mode => FunctionalApplicationMode.FillMask;
    public SicColor Color { get; }
    public static FunctionalApplication Fill(SicColor color) => new(color);
}
