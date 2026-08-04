namespace SIC.Functional.Contracts.Results;

public enum FunctionalArtifactScope : byte { RegionalPayload, SingleRegionFullCanvas, ComposedFullCanvas }

public sealed record FunctionalErrorVector(long DifferentPixels, double DifferentPixelRatio,
    double MeanAbsoluteChannelError, byte MaximumChannelError, double CoverageError, double BoundaryError);

public sealed record FunctionalRenderWork(ulong StaticUnits, ulong DynamicUnits, int EvaluatedSamples, int EvaluatedNodes);

public sealed record FunctionalCandidateMetrics(int EstimatedBytes, FunctionalArtifactScope EstimateScope,
    FunctionalErrorVector Error, FunctionalRenderWork RenderWork, int SearchIterations, int ExploredCandidates,
    int PrunedCandidates, TimeSpan ObservedElapsed);
