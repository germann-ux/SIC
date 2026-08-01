using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record FillCirclePayload(
    float CenterX,
    float CenterY,
    float Radius,
    SicColor Color) : ISicInstructionPayload;
