using SIC.Contracts.Abstractions;

namespace SIC.Contracts.Models.Payloads;

public sealed record EndPayload : ISicInstructionPayload
{
    public static EndPayload Instance { get; } = new();

    private EndPayload()
    {
    }
}
