using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record FillPolygonPayload(
    IReadOnlyList<SicPoint> Points,
    SicColor Color) : ISicInstructionPayload;
