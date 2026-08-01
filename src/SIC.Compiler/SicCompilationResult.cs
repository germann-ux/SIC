using SIC.Contracts.Models;

namespace SIC.Compiler;

public sealed record SicCompilationCandidate(
    string Strategy,
    int SerializedBytes,
    int MainInstructionCount,
    int SymbolCount,
    bool Exact,
    int PatternCount = 0);

public sealed record SicCompilationResult(
    bool Accepted,
    SicProgram? Program,
    byte[]? SerializedBytes,
    string Reason,
    int InstructionCount,
    string Strategy,
    IReadOnlyList<SicCompilationCandidate> Candidates);
