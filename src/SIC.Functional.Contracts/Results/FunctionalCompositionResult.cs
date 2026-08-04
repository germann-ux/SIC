using System.Collections.Immutable;

namespace SIC.Functional.Contracts.Results;

public sealed record FunctionalCompositionResult(ImmutableArray<FunctionalCandidate> Layers, FunctionalCandidateMetrics Metrics,
    string CanonicalHash, ImmutableArray<string> RejectionReasons);
