using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record SetClipRectPayload(
    float X,
    float Y,
    float Width,
    float Height) : ISicInstructionPayload;
