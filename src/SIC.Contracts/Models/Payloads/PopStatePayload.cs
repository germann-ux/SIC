using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record PopStatePayload : ISicInstructionPayload
{
    public static PopStatePayload Instance { get; } = new();

    private PopStatePayload()
    {
    }
}
