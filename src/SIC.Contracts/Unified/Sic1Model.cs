using System.Collections.Immutable;

namespace SIC.Contracts.Unified;

public readonly record struct Q32(long Raw)
{
    public static Q32 FromInt(int value) => new((long)value << 32);
    public double ToDouble() => Raw / 4294967296d;
}
public readonly record struct LinearColor(ushort R, ushort G, ushort B, ushort A);
public readonly record struct Bounds(Q32 X, Q32 Y, Q32 Width, Q32 Height);
public readonly record struct Affine(Q32 M11, Q32 M12, Q32 M21, Q32 M22, Q32 Dx, Q32 Dy)
{
    public static Affine Identity => new(Q32.FromInt(1), default, default, Q32.FromInt(1), default, default);
}

public enum SicValueType : byte
{
    Scalar = 1,
    Bool,
    Vec2,
    Color,
    Alpha,
    Mask,
    Geometry
}
public enum SicOperation : ushort
{
    Constant = 1,
    CoordinateX,
    CoordinateY,
    Add,
    Subtract,
    Multiply,
    Min,
    Max,
    Abs,
    Negate,
    Length,
    CircleSdf,
    EllipseSdf,
    BoxSdf,
    Union,
    Intersection,
    Difference,
    SmoothCoverage,
    Solid,
    Mix,
    WithAlpha,
    MulAlpha,
    MaskAlpha
}
public enum SourceKind : byte
{
    None,
    Literal,
    Traditional,
    Expression,
    Raster
}
public enum TraditionalKind : ushort
{
    Rectangle = 1,
    RoundedRectangle,
    Circle,
    PolygonEvenOdd,
    LinearGradient
}
public enum RasterKind : byte
{
    Rgba8 = 1,
    Mask8
}
public enum FidelityMode : byte
{
    Exact,
    BoundedLossy
}
public enum RepresentationFamily : byte
{
    Traditional = 1,
    Functional = 2,
    Raster = 4,
    Hybrid = 7
}

public sealed record ExpressionNode(SicOperation Operation, SicValueType OutputType, ImmutableArray<uint> Inputs,
                                    ImmutableArray<long> Immediates)
{
    public static ExpressionNode Create(SicOperation op, SicValueType type, IEnumerable<uint>? inputs = null,
                                        params long[] immediates) =>
        new(op, type, (inputs ?? []).ToImmutableArray(), immediates.ToImmutableArray());
}
public sealed record SicExpression(SicValueType OutputType, ImmutableArray<ExpressionNode> Nodes, uint RootNode);
public sealed record TraditionalResource(TraditionalKind Kind, ImmutableArray<long> Values, LinearColor Color);
public sealed record RasterResource(RasterKind Kind, uint Width, uint Height, ImmutableArray<byte> Data);
public readonly record struct Source(SourceKind Kind, SicValueType Type, uint Index, LinearColor Literal)
{
    public static Source None(SicValueType type) => new(SourceKind.None, type, uint.MaxValue, default);
    public static Source LiteralColor(LinearColor color) => new(SourceKind.Literal, SicValueType.Color, uint.MaxValue,
                                                                color);
}
public sealed record Application(Bounds Bounds, Affine Transform, Source Geometry, Source Paint, Source Alpha,
                                 Source Mask, uint? ClipApplication = null, ushort Subdivisions = 1);
public sealed record FidelityPolicy(FidelityMode Mode, byte MaxChannelError, ulong MaxDifferingPixels,
                                    ulong MaxSquaredError, ImmutableArray<byte> SourceSha256)
{
    public static FidelityPolicy Exact(ReadOnlySpan<byte> hash) =>
        new(FidelityMode.Exact, 0, 0, 0, hash.ToArray().ToImmutableArray());
}
public sealed record SicScene(uint Width, uint Height, ImmutableArray<TraditionalResource> Traditional,
                              ImmutableArray<RasterResource> Raster, ImmutableArray<SicExpression> Expressions,
                              ImmutableArray<Application> Applications, FidelityPolicy Fidelity)
{
    public static SicScene Create(uint width, uint height, IEnumerable<Application> applications,
                                  FidelityPolicy fidelity, IEnumerable<TraditionalResource>? traditional = null,
                                  IEnumerable<RasterResource>? raster = null,
                                  IEnumerable<SicExpression>? expressions = null) =>
        new(width, height, (traditional ?? []).ToImmutableArray(), (raster ?? []).ToImmutableArray(),
            (expressions ?? []).ToImmutableArray(), applications.ToImmutableArray(), fidelity);
}

public static class Sic1Limits
{
    public const uint MaxNodes = 65_536, MaxApplications = 65_536;
    public const int MaxDepth = 64;
    public const ulong MaxPixels = 268_435_456, MaxWork = 100_000_000_000;
    public const long MaxBytes = 1L << 30;
}
