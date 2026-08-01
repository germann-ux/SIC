using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record FillLinearGradientPayload(
    float RegionX,
    float RegionY,
    float RegionWidth,
    float RegionHeight,
    float X0,
    float Y0,
    float X1,
    float Y1,
    SicColor Color0,
    SicColor Color1) : ISicInstructionPayload;
