namespace SIC.Contracts.Models;

public sealed record SicProgram(
    SicHeader Header,
    IReadOnlyList<SicInstruction> Instructions,
    string? MetadataJson = null,
    IReadOnlyDictionary<ushort, SicSymbol>? Symbols = null)
{
    public IReadOnlyDictionary<ushort, SicSymbol> SymbolTable { get; } =
        Symbols ?? new Dictionary<ushort, SicSymbol>();
}
