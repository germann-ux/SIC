using SIC.Contracts.Abstractions;
using SIC.Contracts.Enums;

namespace SIC.Contracts.Models;

public sealed record SicInstruction(SicOpcode Opcode, ISicInstructionPayload Payload);
