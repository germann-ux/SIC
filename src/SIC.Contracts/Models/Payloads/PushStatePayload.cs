using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record PushStatePayload : ISicInstructionPayload
{
    public static PushStatePayload Instance { get; } = new();

    private PushStatePayload()
    {
    }
}
