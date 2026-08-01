namespace SIC.Contracts.Models;

public sealed record SicProgram(
    SicHeader Header,
    IReadOnlyList<SicInstruction> Instructions,
    string? MetadataJson = null,
    IReadOnlyDictionary<ushort, SicSymbol>? Symbols = null,
    IReadOnlyList<SicColor>? Palette = null)
{
    private static readonly IReadOnlyDictionary<ushort, SicSymbol> EmptySymbols =
        new Dictionary<ushort, SicSymbol>();

    public IReadOnlyDictionary<ushort, SicSymbol> SymbolTable => Symbols ?? EmptySymbols;

    public IReadOnlyList<SicColor> ColorPalette => Palette ?? Array.Empty<SicColor>();
}
