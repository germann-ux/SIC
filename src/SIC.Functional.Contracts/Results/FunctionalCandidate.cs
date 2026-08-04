using System.Collections.Immutable;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;

namespace SIC.Functional.Contracts.Results;

public sealed record FunctionalCandidate(string Family, FunctionalRegion Region, FunctionalExpression Expression,
    FunctionalExpression QuantizedExpression, FunctionalApplication Application, FunctionalCandidateMetrics Metrics,
    int CurveSubdivisions, ImmutableArray<string> RejectionReasons);

public sealed record FunctionalRegionReport(string RegionId, int ExploredCandidates, int PrunedCandidates,
    int SearchIterations, ImmutableArray<FunctionalCandidate> ParetoFrontier, ImmutableArray<string> RejectionReasons);

public sealed record FunctionalSynthesisResult(ImmutableArray<FunctionalRegionReport> Regions,
    ImmutableArray<FunctionalCompositionResult> Compositions, bool LimitsReached);
