namespace SIC.Contracts.Models;

public sealed record SicPattern(
    ushort Id,
    float TileWidth,
    float TileHeight,
    IReadOnlyList<SicInstruction> Instructions);
