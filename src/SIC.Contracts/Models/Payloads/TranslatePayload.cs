using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record TranslatePayload(float DeltaX, float DeltaY) : ISicInstructionPayload;
