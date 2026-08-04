using System.Collections.Immutable;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Analysis;

public sealed class FunctionalRasterSnapshot
{
    private readonly ImmutableArray<byte> _rgba;
    private FunctionalRasterSnapshot(uint width, uint height, ImmutableArray<byte> rgba) => (Width, Height, _rgba) = (width, height, rgba);
    public uint Width { get; }
    public uint Height { get; }
    public ReadOnlySpan<byte> Pixels => _rgba.AsSpan();
    public static FunctionalRasterSnapshot CopyFrom(SicImage source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new(source.Width, source.Height, source.Pixels.ToArray().ToImmutableArray());
    }
}
