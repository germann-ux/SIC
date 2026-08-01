using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

/// <summary>Tiles a symbol over a rectangular region without emitting one instruction per instance.</summary>
public sealed record DrawPatternPayload(
    ushort PatternId,
    float X,
    float Y,
    float Width,
    float Height) : ISicInstructionPayload;
