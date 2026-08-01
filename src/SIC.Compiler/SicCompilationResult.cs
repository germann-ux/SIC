using SIC.Contracts.Models;

namespace SIC.Compiler;

public sealed record SicCompilationResult(
    bool Accepted,
    SicProgram? Program,
    byte[]? SerializedBytes,
    string Reason,
    int InstructionCount);
