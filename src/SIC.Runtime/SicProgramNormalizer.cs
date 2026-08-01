using SIC.Contracts.Models;

namespace SIC.Runtime;

public sealed class SicProgramNormalizer
{
    public SicProgram Normalize(SicProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        Dictionary<ushort, SicSymbol> symbols = program.SymbolTable.ToDictionary(
            pair => pair.Key,
            pair => pair.Value with { Instructions = pair.Value.Instructions.ToArray() });
        Dictionary<ushort, SicPattern> patterns = program.PatternTable.ToDictionary(
            pair => pair.Key,
            pair => pair.Value with { Instructions = pair.Value.Instructions.ToArray() });
        return program with
        {
            Instructions = program.Instructions.ToArray(),
            Symbols = symbols,
            Palette = program.ColorPalette.ToArray(),
            Patterns = patterns
        };
    }
}
