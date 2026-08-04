namespace SIC.Functional.Contracts.Results;

public enum FunctionalArtifactScope : byte { RegionalPayload, SingleRegionFullCanvas, ComposedFullCanvas }

public sealed record FunctionalErrorVector(long DifferentPixels, double DifferentPixelRatio,
    double MeanAbsoluteChannelError, byte MaximumChannelError, double CoverageError, double BoundaryError);

public sealed record FunctionalCompileWork(ulong StaticUnits, int Nodes, int Edges, int Parameters);

public sealed record FunctionalRenderWork(ulong StaticUnits, ulong DynamicUnits, int EvaluatedSamples, int EvaluatedNodes);

public sealed record FunctionalComplexityVector(int Nodes, int Depth, int Parameters, int MaximumFanOut,
    int CompositionNodes);

public sealed record FunctionalNumericalRisk(int ExtremeValues, int SensitiveOperations, int DegenerateOperations,
    int PreventedNonFiniteValues);

public sealed record FunctionalCandidateMetrics(int EstimatedBytes, FunctionalArtifactScope EstimateScope,
    FunctionalErrorVector Error, FunctionalCompileWork CompileWork, FunctionalRenderWork RenderWork,
    FunctionalComplexityVector Complexity, FunctionalNumericalRisk NumericalRisk, string CostPolicyVersion,
    double WeightedScore, int SearchIterations, int ExploredCandidates, int PrunedCandidates,
    TimeSpan ObservedElapsed);
