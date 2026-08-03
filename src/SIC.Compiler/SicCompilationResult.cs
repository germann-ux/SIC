using SIC.Contracts.Models;

namespace SIC.Compiler;

public sealed record SicCompilationCandidate(
    string Strategy,
    int SerializedBytes,
    int MainInstructionCount,
    int SymbolCount,
    bool Exact,
    int PatternCount = 0,
    bool Applicable = true,
    int? EstimatedBytes = null,
    TimeSpan? Elapsed = null,
    string? DiscardReason = null,
    Pipeline.SicCandidateFidelity? Fidelity = null,
    string? Description = null);

public sealed record SicCompilationResult(
    bool Accepted,
    SicProgram? Program,
    byte[]? SerializedBytes,
    string Reason,
    int InstructionCount,
    string Strategy,
    IReadOnlyList<SicCompilationCandidate> Candidates);
