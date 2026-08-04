using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using SIC.Contracts.Models;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Core;
using SIC.Functional.Rendering;
using SIC.Functional.Synthesis.Analysis;
using SIC.Functional.Synthesis.Cost;
using SIC.Rendering;
using FunctionalRenderWorkCounter = SIC.Functional.Rendering.FunctionalRenderWorkCounter;

namespace SIC.Functional.Synthesis.Composition;

public sealed class FunctionalCandidateComposer
{
    public FunctionalCompositionResult Compose(FunctionalRasterSnapshot source, IEnumerable<FunctionalCandidate> orderedLayers,
        FunctionalSynthesisProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(orderedLayers); ArgumentNullException.ThrowIfNull(profile);
        var layers = orderedLayers.ToImmutableArray();
        if (layers.IsEmpty) throw new ArgumentException("At least one layer is required.", nameof(orderedLayers));
        if (layers.Length > profile.Limits.MaximumCompositionDepth) throw new ArgumentException("Composition depth exceeds the profile.", nameof(orderedLayers));
        var output = new SicImage(source.Width, source.Height);
        ulong staticWork = 0, dynamicWork = 0; int samples = 0, nodes = 0, estimatedBytes = 40;
        var identity = new StringBuilder("composed-v1|");
        foreach (var layer in layers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var compiled = FunctionalExpressionCompiler.Compile(layer.QuantizedExpression);
            if (!compiled.Success) throw new ArgumentException("A layer contains an invalid quantized expression.", nameof(orderedLayers));
            identity.Append(layer.Region.Id).Append(':').Append(compiled.Expression.CanonicalForm).Append(':')
                .Append(layer.Application.Color).Append('|');
            var counter = new FunctionalRenderWorkCounter();
            var raster = new FunctionalRasterizer().RasterizeMask(source.Width, source.Height, compiled.Expression,
                layer.Application, FunctionalCoveragePolicy.BinaryPixelCenter, counter);
            Blend(output, raster);
            staticWork = checked(staticWork + layer.Metrics.RenderWork.StaticUnits);
            dynamicWork = checked(dynamicWork + counter.DynamicUnits);
            samples = checked(samples + counter.EvaluatedSamples); nodes = checked(nodes + counter.EvaluatedNodes);
            estimatedBytes = checked(estimatedBytes + FunctionalCostEvaluator.EstimateRegionalPayload(layer.QuantizedExpression) + 8);
        }
        var error = FunctionalQualityEvaluator.Compare(source, output);
        var metrics = new FunctionalCandidateMetrics(estimatedBytes, FunctionalArtifactScope.ComposedFullCanvas, error,
            new(staticWork, dynamicWork, samples, nodes), layers.Sum(l => l.Metrics.SearchIterations),
            layers.Sum(l => l.Metrics.ExploredCandidates), layers.Sum(l => l.Metrics.PrunedCandidates), TimeSpan.Zero);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity.ToString()))).ToLowerInvariant();
        var rejection = error.MaximumChannelError <= profile.MaximumChannelError && error.DifferentPixelRatio <= profile.MaximumDifferentPixelRatio
            ? ImmutableArray<string>.Empty : ImmutableArray.Create("GlobalQualityLimit");
        return new(layers, metrics, hash, rejection);
    }

    private static void Blend(SicImage destination, SicImage source)
    {
        for (int y = 0; y < (int)source.Height; y++)
        for (int x = 0; x < (int)source.Width; x++)
        {
            int i = ((y * (int)source.Width) + x) * 4;
            if (source.Pixels[i + 3] != 0) destination.BlendPixel(x, y, new SicColor(source.Pixels[i], source.Pixels[i + 1], source.Pixels[i + 2], source.Pixels[i + 3]));
        }
    }
}
