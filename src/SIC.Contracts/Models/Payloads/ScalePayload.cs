using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record ScalePayload(float ScaleX, float ScaleY) : ISicInstructionPayload;
