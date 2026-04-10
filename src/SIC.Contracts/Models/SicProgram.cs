namespace SIC.Contracts.Models;

public sealed record SicProgram(
    SicHeader Header,
    IReadOnlyList<SicInstruction> Instructions,
    string? MetadataJson = null);
