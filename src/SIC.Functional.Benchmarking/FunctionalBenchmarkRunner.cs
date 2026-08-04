using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Synthesis;
using SIC.Functional.Synthesis.Analysis;
using SIC.Functional.Synthesis.Composition;
using SIC.Rendering;

namespace SIC.Functional.Benchmarking;

public sealed class FunctionalBenchmarkRunner
{
    public FunctionalBenchmarkResult Run(string corpusId, SicImage source, FunctionalBaselineSizes baselines,
        FunctionalSynthesisProfile profile, int seed = 0, CancellationToken cancellationToken = default) =>
        RunDetailed(corpusId, source, baselines, profile, seed, cancellationToken).Result;

    public FunctionalBenchmarkExecution RunDetailed(string corpusId, SicImage source,
        FunctionalBaselineSizes baselines, FunctionalSynthesisProfile profile, int seed = 0,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(corpusId))
            throw new ArgumentException("Corpus id is required.", nameof(corpusId));
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(baselines);
        ArgumentNullException.ThrowIfNull(profile);

        var engine = new FunctionalSynthesisEngine();
        _ = engine.Synthesize(source, profile, cancellationToken); // deterministic warmup
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        var synthesis = engine.Synthesize(source, profile, cancellationToken);
        watch.Stop();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        var composed = synthesis.Compositions.Where(value => value.RejectionReasons.IsEmpty)
            .OrderBy(value => value.Metrics.WeightedScore)
            .ThenBy(value => value.Metrics.EstimatedBytes)
            .ThenBy(value => value.CanonicalHash, StringComparer.Ordinal).FirstOrDefault();
        var rejections = synthesis.Regions.SelectMany(region => region.RejectionReasons)
            .Concat(synthesis.Compositions.SelectMany(value => value.RejectionReasons))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        byte[]? functionalRgba = null;
        if (composed is not null)
        {
            var snapshot = FunctionalRasterSnapshot.CopyFrom(source);
            functionalRgba = new FunctionalCandidateComposer().Render(snapshot, composed.Layers, profile,
                cancellationToken).Pixels.ToArray();
            string hash = Convert.ToHexString(SHA256.HashData(functionalRgba)).ToLowerInvariant();
            if (!StringComparer.Ordinal.Equals(hash, composed.RgbaSha256))
                throw new InvalidOperationException("The functional artifact hash is not repeatable.");
        }

        double megaPixelsPerSecond = watch.Elapsed.TotalSeconds == 0
            ? double.PositiveInfinity
            : ((double)source.Width * source.Height / 1_000_000d) / watch.Elapsed.TotalSeconds;
        var performance = new FunctionalBenchmarkPerformance(watch.Elapsed, allocated, megaPixelsPerSecond,
            composed?.Metrics.CompileWork, composed?.Metrics.RenderWork);
        string decision = composed is null
            ? "Rejected"
            : composed.Metrics.EstimatedBytes < baselines.BestComparableLosslessBytes
                ? "PotentialValueEstimateOnly"
                : "RejectedByComparableCostEstimate";
        var result = new FunctionalBenchmarkResult(corpusId, (int)source.Width, (int)source.Height,
            Convert.ToHexString(SHA256.HashData(source.Pixels)).ToLowerInvariant(),
            profile.QualityMode.ToString(), profile, seed, baselines,
            composed?.Metrics.EstimatedBytes, composed?.Metrics.EstimateScope, composed?.Metrics.Error,
            composed?.RgbaSha256, composed?.CanonicalHash,
            composed?.CanonicalForms ?? [], performance, decision, rejections);
        return new(result, functionalRgba);
    }

    public static string ToJson(FunctionalBenchmarkResult result)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return JsonSerializer.Serialize(result, options);
    }

    public static string ToCsv(FunctionalBenchmarkResult result) =>
        "corpus,width,height,source_sha256,functional_rgba_sha256,profile,seed,sic_exact,png,webp_lossless,functional_estimate,scope,decision,canonical_hash\n" +
        string.Join(',', result.CorpusId, result.Width, result.Height, result.SourceSha256,
            result.FunctionalRgbaSha256 ?? "", result.Profile, result.Seed, result.Baselines.SicExactBytes,
            result.Baselines.PngBytes, result.Baselines.WebpLosslessBytes?.ToString() ?? "",
            result.FunctionalEstimatedBytes?.ToString() ?? "", result.EstimateScope?.ToString() ?? "",
            result.Decision, result.CanonicalHash ?? "");

    public static string ToMarkdown(FunctionalBenchmarkResult result)
    {
        var builder = new StringBuilder("| Corpus | Size | SIC exact | PNG | WebP lossless | Functional estimate | Scope | Decision |\n|---|---:|---:|---:|---:|---:|---|---|\n");
        builder.Append('|').Append(result.CorpusId).Append('|').Append(result.Width).Append('x').Append(result.Height).Append('|')
            .Append(result.Baselines.SicExactBytes).Append('|').Append(result.Baselines.PngBytes).Append('|')
            .Append(result.Baselines.WebpLosslessBytes?.ToString() ?? "unavailable").Append('|')
            .Append(result.FunctionalEstimatedBytes?.ToString() ?? "rejected").Append('|')
            .Append(result.EstimateScope?.ToString() ?? "n/a").Append('|').Append(result.Decision).Append('|');
        return builder.ToString();
    }
}
