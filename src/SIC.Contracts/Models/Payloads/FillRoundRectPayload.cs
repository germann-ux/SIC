using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record FillRoundRectPayload(
    float X,
    float Y,
    float Width,
    float Height,
    float Radius,
    SicColor Color) : ISicInstructionPayload;
