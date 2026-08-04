using SIC.Functional.Contracts.Results;

namespace SIC.Functional.Benchmarking;

public sealed record FunctionalBaselineSizes(int SicExactBytes, int PngBytes, int WebpLosslessBytes);

public sealed record FunctionalBenchmarkResult(string CorpusId, int Width, int Height, string SourceSha256,
    string Profile, int Seed, FunctionalBaselineSizes Baselines, int? FunctionalEstimatedBytes,
    FunctionalArtifactScope? EstimateScope, FunctionalErrorVector? Error, ulong? StaticWork, ulong? DynamicWork,
    string? CanonicalHash, IReadOnlyList<string> RejectionReasons);
