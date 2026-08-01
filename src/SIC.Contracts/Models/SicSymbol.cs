namespace SIC.Contracts.Models;

public sealed record SicSymbol(
    ushort Id,
    float BoundsX,
    float BoundsY,
    float BoundsWidth,
    float BoundsHeight,
    IReadOnlyList<SicInstruction> Instructions);
