using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Core;
using SIC.Functional.Contracts.Geometry;

namespace SIC.Functional.Benchmarking.Tests;

public sealed class FunctionalBenchmarkRunnerTests
{
    [Fact]
    public void VersionedCorpusAndReportsAreReproducible()
    {
        var corpus = FunctionalCorpus.Create(16, 42);
        Assert.Equal("ABCDEFGHIJ", string.Concat(corpus.Select(value => value.Id)));
        var runner = new FunctionalBenchmarkRunner();
        var baseline = new FunctionalBaselineSizes(500, 400, 450);
        var first = runner.Run("C", corpus[2].Image, baseline, FunctionalSynthesisProfile.ConservativeExact(), 42);
        var second = runner.Run("C", corpus[2].Image, baseline, FunctionalSynthesisProfile.ConservativeExact(), 42);
        Assert.Equal(first.SourceSha256, second.SourceSha256);
        Assert.Equal(first.CanonicalHash, second.CanonicalHash);
        Assert.True(first.FunctionalEstimatedBytes <= baseline.SicExactBytes * 0.9, "The complete functional estimate should clear the preliminary 10% gate for the circle corpus.");
        Assert.Contains("ComposedFullCanvas", FunctionalBenchmarkRunner.ToJson(first));
        Assert.StartsWith("corpus,width", FunctionalBenchmarkRunner.ToCsv(first));
        Assert.Contains("| Corpus |", FunctionalBenchmarkRunner.ToMarkdown(first));
    }

    [Fact]
    public void NoiseAndPhotographProxiesAreRejectedWithinBudgets()
    {
        var corpus = FunctionalCorpus.Create(16, 7);
        var runner = new FunctionalBenchmarkRunner();
        foreach (var item in corpus.Where(value => value.Id is "H" or "I"))
        {
            var result = runner.Run(item.Id, item.Image, new(500, 400, 450), FunctionalSynthesisProfile.ConservativeExact(), item.Seed);
            Assert.Null(result.FunctionalEstimatedBytes);
        }
    }

    [Fact]
    public void EvaluatorAndRasterizerAreMeasuredSeparatelyAgainstPredeclaredThresholds()
    {
        var expression = FunctionalExpression.CreateValidated([new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, new(0, 0, 16, 16), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        var evaluator = FunctionalPerformanceMeasurement.MeasureEvaluator(compiled, 1024);
        var rasterizer = FunctionalPerformanceMeasurement.MeasureRasterizer(16, 16, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)));
        Assert.True(evaluator.MegaPixelsPerSecond >= FunctionalPerformanceMeasurement.MinimumEvaluatorMegaPixelsPerSecond);
        Assert.True(rasterizer.MegaPixelsPerSecond >= FunctionalPerformanceMeasurement.MinimumRasterizerMegaPixelsPerSecond);
        Assert.Equal("evaluator", evaluator.Stage); Assert.Equal("rasterizer", rasterizer.Stage);
    }

    [Fact]
    public void SmokeRunKeepsWebpUnavailableWithoutSuppressingFunctionalEvidence()
    {
        var circle = FunctionalCorpus.Create(16, 99).Single(item => item.Id == "C");
        var execution = new FunctionalBenchmarkRunner().RunDetailed(circle.Id, circle.Image,
            new FunctionalBaselineSizes(500, 400, null), FunctionalSynthesisProfile.ConservativeExact(), 99);
        Assert.Null(execution.Result.Baselines.WebpLosslessBytes);
        Assert.NotNull(execution.Result.FunctionalEstimatedBytes);
        Assert.NotNull(execution.FunctionalRgba);
        Assert.Equal(execution.Result.FunctionalRgbaSha256,
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(execution.FunctionalRgba!)).ToLowerInvariant());
        Assert.Equal("PotentialValueEstimateOnly", execution.Result.Decision);
        Assert.NotEmpty(execution.Result.CanonicalForms);
        Assert.True(execution.Result.Performance.AllocatedBytes >= 0);
        Assert.True(double.IsFinite(execution.Result.Performance.MegaPixelsPerSecond));
        Assert.Contains("unavailable", FunctionalBenchmarkRunner.ToMarkdown(execution.Result));
        Assert.Contains("functional_rgba_sha256", FunctionalBenchmarkRunner.ToCsv(execution.Result));
    }
}
