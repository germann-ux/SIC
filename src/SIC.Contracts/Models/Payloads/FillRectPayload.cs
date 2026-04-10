using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record FillRectPayload(
    float X,
    float Y,
    float Width,
    float Height,
    SicColor Color) : ISicInstructionPayload;
