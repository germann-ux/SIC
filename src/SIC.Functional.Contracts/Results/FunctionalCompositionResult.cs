using System.Collections.Immutable;

namespace SIC.Functional.Contracts.Results;

public sealed record FunctionalCompositionResult(ImmutableArray<FunctionalCandidate> Layers, FunctionalCandidateMetrics Metrics,
    string CanonicalHash, string RgbaSha256, ImmutableArray<string> CanonicalForms,
    ImmutableArray<string> RejectionReasons);
