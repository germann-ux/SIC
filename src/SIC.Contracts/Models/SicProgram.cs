namespace SIC.Contracts.Models;

public sealed record SicProgram(
    SicHeader Header,
    IReadOnlyList<SicInstruction> Instructions,
    string? MetadataJson = null,
    IReadOnlyDictionary<ushort, SicSymbol>? Symbols = null,
    IReadOnlyList<SicColor>? Palette = null,
    IReadOnlyDictionary<ushort, SicPattern>? Patterns = null)
{
    private static readonly IReadOnlyDictionary<ushort, SicSymbol> EmptySymbols =
        new Dictionary<ushort, SicSymbol>();
    private static readonly IReadOnlyDictionary<ushort, SicPattern> EmptyPatterns =
        new Dictionary<ushort, SicPattern>();

    public IReadOnlyDictionary<ushort, SicSymbol> SymbolTable => Symbols ?? EmptySymbols;

    public IReadOnlyList<SicColor> ColorPalette => Palette ?? Array.Empty<SicColor>();
    public IReadOnlyDictionary<ushort, SicPattern> PatternTable => Patterns ?? EmptyPatterns;
}
