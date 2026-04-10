using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record ClearPayload(SicColor Color) : ISicInstructionPayload;
