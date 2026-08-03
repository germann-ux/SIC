namespace SIC.Selection;

/// <summary>Makes the final storage decision from measured, lossless representation sizes.</summary>
public sealed class SicFormatArbiter
{
    public SicFormatChoice Decide(int pngBytes, int? losslessWebPBytes, int? exactSicBytes)
    {
        if (pngBytes < 0 || losslessWebPBytes < 0 || exactSicBytes < 0) throw new ArgumentOutOfRangeException(nameof(pngBytes));
        if (exactSicBytes is int sic && sic < pngBytes && (losslessWebPBytes is null || sic < losslessWebPBytes)) return SicFormatChoice.Sic;
        if (losslessWebPBytes is int webP && webP < pngBytes) return SicFormatChoice.WebP;
        return SicFormatChoice.Png;
    }
}
