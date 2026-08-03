namespace SIC.Compiler;

/// <summary>PNG frontend retained for source compatibility. Structural compilation is raster-based.</summary>
public sealed class SicPngCompiler
{
    private readonly SicRasterCompiler _compiler;

    public SicPngCompiler() : this(new SicRasterCompiler()) { }

    public SicPngCompiler(SicRasterCompiler compiler) =>
        _compiler = compiler ?? throw new ArgumentNullException(nameof(compiler));

    public SicCompilationResult Compile(byte[] pngBytes, bool requireSmallerThanSource = true)
    {
        ArgumentNullException.ThrowIfNull(pngBytes);
        var raster = new SicPngDecoder().Decode(pngBytes);
        return _compiler.Compile(raster, requireSmallerThanSource ? pngBytes.Length : null);
    }
}
