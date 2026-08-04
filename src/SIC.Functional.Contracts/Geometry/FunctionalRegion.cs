using System.Collections.Immutable;

namespace SIC.Functional.Contracts.Geometry;

public sealed class FunctionalRegion
{
    private readonly ImmutableArray<byte> _coverageMask;
    private FunctionalRegion(string id, FunctionalBounds bounds, ImmutableArray<byte> coverageMask) =>
        (Id, Bounds, _coverageMask) = (id, bounds, coverageMask);

    public string Id { get; }
    public FunctionalBounds Bounds { get; }
    public ReadOnlySpan<byte> CoverageMask => _coverageMask.AsSpan();

    public static FunctionalRegion Create(string id, FunctionalBounds bounds, ReadOnlySpan<byte> coverageMask)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A deterministic region id is required.", nameof(id));
        int expected = checked(bounds.Width * bounds.Height);
        if (coverageMask.Length != expected) throw new ArgumentException("Coverage mask dimensions do not match the bounds.", nameof(coverageMask));
        if (coverageMask.IndexOfAnyExcept((byte)0, (byte)255) >= 0) throw new ArgumentException("Coverage must be binary (0 or 255).", nameof(coverageMask));
        return new(id, bounds, coverageMask.ToArray().ToImmutableArray());
    }
}
