using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Synthesis;
using SIC.Rendering;

namespace SIC.Functional.Benchmarking;

public sealed class FunctionalBenchmarkRunner
{
    public FunctionalBenchmarkResult Run(string corpusId, SicImage source, FunctionalBaselineSizes baselines,
        FunctionalSynthesisProfile profile, int seed = 0, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(corpusId)) throw new ArgumentException("Corpus id is required.", nameof(corpusId));
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(baselines); ArgumentNullException.ThrowIfNull(profile);
        var synthesis = new FunctionalSynthesisEngine().Synthesize(source, profile, cancellationToken);
        var composed = synthesis.Compositions.Where(value => value.RejectionReasons.IsEmpty)
            .OrderBy(value => value.Metrics.EstimatedBytes).ThenBy(value => value.CanonicalHash, StringComparer.Ordinal).FirstOrDefault();
        var rejections = synthesis.Regions.SelectMany(region => region.RejectionReasons)
            .Concat(synthesis.Compositions.SelectMany(value => value.RejectionReasons)).Order(StringComparer.Ordinal).ToArray();
        return new(corpusId, (int)source.Width, (int)source.Height,
            Convert.ToHexString(SHA256.HashData(source.Pixels)).ToLowerInvariant(), profile.QualityMode.ToString(), seed, baselines,
            composed?.Metrics.EstimatedBytes, composed?.Metrics.EstimateScope, composed?.Metrics.Error,
            composed?.Metrics.RenderWork.StaticUnits, composed?.Metrics.RenderWork.DynamicUnits, composed?.CanonicalHash, rejections);
    }

    public static string ToJson(FunctionalBenchmarkResult result)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return JsonSerializer.Serialize(result, options);
    }

    public static string ToCsv(FunctionalBenchmarkResult result) =>
        "corpus,width,height,source_sha256,profile,seed,sic_exact,png,webp_lossless,functional_estimate,scope,canonical_hash\n" +
        string.Join(',', result.CorpusId, result.Width, result.Height, result.SourceSha256, result.Profile, result.Seed,
            result.Baselines.SicExactBytes, result.Baselines.PngBytes, result.Baselines.WebpLosslessBytes,
            result.FunctionalEstimatedBytes?.ToString() ?? "", result.EstimateScope?.ToString() ?? "", result.CanonicalHash ?? "");

    public static string ToMarkdown(FunctionalBenchmarkResult result)
    {
        var b = new StringBuilder("| Corpus | Size | SIC exact | PNG | WebP lossless | Functional estimate | Scope |\n|---|---:|---:|---:|---:|---:|---|\n");
        b.Append('|').Append(result.CorpusId).Append('|').Append(result.Width).Append('x').Append(result.Height).Append('|')
            .Append(result.Baselines.SicExactBytes).Append('|').Append(result.Baselines.PngBytes).Append('|')
            .Append(result.Baselines.WebpLosslessBytes).Append('|').Append(result.FunctionalEstimatedBytes?.ToString() ?? "rejected")
            .Append('|').Append(result.EstimateScope?.ToString() ?? "n/a").Append('|');
        return b.ToString();
    }
}
