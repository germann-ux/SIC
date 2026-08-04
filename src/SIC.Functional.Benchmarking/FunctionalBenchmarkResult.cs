using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;

namespace SIC.Functional.Benchmarking;

public sealed record FunctionalBaselineSizes(int SicExactBytes, int PngBytes, int? WebpLosslessBytes)
{
    public int BestComparableLosslessBytes => new[] { SicExactBytes, PngBytes }
        .Append(WebpLosslessBytes ?? int.MaxValue).Min();
}

public sealed record FunctionalBenchmarkPerformance(TimeSpan SynthesisElapsed, long AllocatedBytes,
    double MegaPixelsPerSecond, FunctionalCompileWork? CompileWork, FunctionalRenderWork? RenderWork);

public sealed record FunctionalBenchmarkResult(string CorpusId, int Width, int Height, string SourceSha256,
    string Profile, FunctionalSynthesisProfile SynthesisProfile, int Seed, FunctionalBaselineSizes Baselines,
    int? FunctionalEstimatedBytes, FunctionalArtifactScope? EstimateScope, FunctionalErrorVector? Error,
    string? FunctionalRgbaSha256, string? CanonicalHash, IReadOnlyList<string> CanonicalForms,
    FunctionalBenchmarkPerformance Performance, string Decision, IReadOnlyList<string> RejectionReasons);

public sealed record FunctionalBenchmarkExecution(FunctionalBenchmarkResult Result, byte[]? FunctionalRgba);
