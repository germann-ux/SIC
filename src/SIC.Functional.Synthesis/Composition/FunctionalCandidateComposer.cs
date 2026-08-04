using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using SIC.Contracts.Models;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Core;
using SIC.Functional.Rendering;
using SIC.Functional.Synthesis.Analysis;
using SIC.Functional.Synthesis.Cost;
using SIC.Rendering;
using RenderingWorkCounter = SIC.Functional.Rendering.FunctionalRenderWorkCounter;

namespace SIC.Functional.Synthesis.Composition;

public sealed class FunctionalCandidateComposer
{
    public FunctionalCompositionResult Compose(FunctionalRasterSnapshot source,
        IEnumerable<FunctionalCandidate> orderedLayers, FunctionalSynthesisProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(orderedLayers);
        ArgumentNullException.ThrowIfNull(profile);
        var layers = orderedLayers.ToImmutableArray();
        ValidateLayerCount(layers, profile);
        var rendered = RenderCore(source, layers, cancellationToken);
        var error = FunctionalQualityEvaluator.Compare(source, rendered.Image);
        var compileWork = new FunctionalCompileWork(
            Sum(layers, layer => layer.Metrics.CompileWork.StaticUnits),
            layers.Sum(layer => layer.Metrics.CompileWork.Nodes),
            layers.Sum(layer => layer.Metrics.CompileWork.Edges),
            layers.Sum(layer => layer.Metrics.CompileWork.Parameters));
        var complexity = new FunctionalComplexityVector(
            layers.Sum(layer => layer.Metrics.Complexity.Nodes),
            layers.Max(layer => layer.Metrics.Complexity.Depth),
            layers.Sum(layer => layer.Metrics.Complexity.Parameters),
            layers.Max(layer => layer.Metrics.Complexity.MaximumFanOut),
            Math.Max(0, layers.Length - 1));
        var numericalRisk = new FunctionalNumericalRisk(
            layers.Sum(layer => layer.Metrics.NumericalRisk.ExtremeValues),
            layers.Sum(layer => layer.Metrics.NumericalRisk.SensitiveOperations),
            layers.Sum(layer => layer.Metrics.NumericalRisk.DegenerateOperations),
            layers.Sum(layer => layer.Metrics.NumericalRisk.PreventedNonFiniteValues));
        double score = layers.Sum(layer => layer.Metrics.WeightedScore) +
            profile.CostPolicy.LambdaError * (error.DifferentPixelRatio + error.MeanAbsoluteChannelError / 255d +
                error.MaximumChannelError / 255d + error.CoverageError + error.BoundaryError);
        var metrics = new FunctionalCandidateMetrics(rendered.EstimatedBytes,
            FunctionalArtifactScope.ComposedFullCanvas, error, compileWork,
            new(rendered.StaticWork, rendered.DynamicWork, rendered.Samples, rendered.Nodes),
            complexity, numericalRisk, profile.CostPolicy.Version, score,
            layers.Sum(layer => layer.Metrics.SearchIterations),
            layers.Sum(layer => layer.Metrics.ExploredCandidates),
            layers.Sum(layer => layer.Metrics.PrunedCandidates), TimeSpan.Zero);
        string canonicalHash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(rendered.Identity))).ToLowerInvariant();
        string rgbaHash = Convert.ToHexString(SHA256.HashData(rendered.Image.Pixels)).ToLowerInvariant();
        var rejection = FunctionalCostEvaluator.MeetsQuality(error, profile)
            ? ImmutableArray<string>.Empty
            : ImmutableArray.Create("GlobalQualityLimit");
        return new(layers, metrics, canonicalHash, rgbaHash, rendered.CanonicalForms, rejection);
    }

    public SicImage Render(FunctionalRasterSnapshot source, IEnumerable<FunctionalCandidate> orderedLayers,
        FunctionalSynthesisProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(orderedLayers);
        ArgumentNullException.ThrowIfNull(profile);
        var layers = orderedLayers.ToImmutableArray();
        ValidateLayerCount(layers, profile);
        return RenderCore(source, layers, cancellationToken).Image;
    }

    private static CompositionRender RenderCore(FunctionalRasterSnapshot source,
        ImmutableArray<FunctionalCandidate> layers, CancellationToken cancellationToken)
    {
        var output = new SicImage(source.Width, source.Height);
        ulong staticWork = 0, dynamicWork = 0;
        int samples = 0, nodes = 0, estimatedBytes = 40;
        var identity = new StringBuilder("composed-v1|");
        var canonicalForms = ImmutableArray.CreateBuilder<string>(layers.Length);

        foreach (var layer in layers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var compiled = FunctionalExpressionCompiler.Compile(layer.QuantizedExpression);
            if (!compiled.Success)
                throw new ArgumentException("A layer contains an invalid quantized expression.", nameof(layers));
            canonicalForms.Add(compiled.Expression.CanonicalForm);
            identity.Append(layer.Region.Id).Append(':').Append(compiled.Expression.CanonicalForm).Append(':')
                .Append(layer.Application.Color).Append(':').Append(layer.Application.Mode).Append(':')
                .Append(layer.CurveSubdivisions).Append('|');
            var counter = new RenderingWorkCounter();
            SicImage raster;
            ulong layerStaticWork;
            if (layer.Application.Mode == FunctionalApplicationMode.FillMask)
            {
                layerStaticWork = FunctionalRenderWorkEstimator.EstimateMask(source.Width, source.Height,
                    compiled.Expression, FunctionalCoveragePolicy.BinaryPixelCenter, out _);
                raster = new FunctionalRasterizer().RasterizeMask(source.Width, source.Height,
                    compiled.Expression, layer.Application, FunctionalCoveragePolicy.BinaryPixelCenter, counter);
            }
            else
            {
                layerStaticWork = FunctionalRenderWorkEstimator.EstimateCurve(source.Width, source.Height,
                    compiled.Expression, FunctionalCoveragePolicy.BinaryPixelCenter, layer.CurveSubdivisions, out _);
                raster = new FunctionalRasterizer().RasterizeCurve(source.Width, source.Height,
                    compiled.Expression, layer.Application, FunctionalCoveragePolicy.BinaryPixelCenter,
                    layer.CurveSubdivisions, counter);
            }
            Blend(output, raster);
            staticWork = checked(staticWork + layerStaticWork);
            dynamicWork = checked(dynamicWork + counter.DynamicUnits);
            samples = checked(samples + counter.EvaluatedSamples);
            nodes = checked(nodes + counter.EvaluatedNodes);
            estimatedBytes = checked(estimatedBytes +
                FunctionalCostEvaluator.EstimateRegionalPayload(layer.QuantizedExpression) + 8);
        }

        return new(output, staticWork, dynamicWork, samples, nodes, estimatedBytes,
            identity.ToString(), canonicalForms.ToImmutable());
    }

    private static void ValidateLayerCount(ImmutableArray<FunctionalCandidate> layers,
        FunctionalSynthesisProfile profile)
    {
        if (layers.IsEmpty) throw new ArgumentException("At least one layer is required.", nameof(layers));
        if (layers.Length > profile.Limits.MaximumCompositionDepth)
            throw new ArgumentException("Composition depth exceeds the profile.", nameof(layers));
    }

    private static void Blend(SicImage destination, SicImage source)
    {
        for (int y = 0; y < (int)source.Height; y++)
            for (int x = 0; x < (int)source.Width; x++)
            {
                int index = ((y * (int)source.Width) + x) * 4;
                if (source.Pixels[index + 3] != 0)
                    destination.BlendPixel(x, y, new SicColor(source.Pixels[index], source.Pixels[index + 1],
                        source.Pixels[index + 2], source.Pixels[index + 3]));
            }
    }

    private static ulong Sum(IEnumerable<FunctionalCandidate> layers,
        Func<FunctionalCandidate, ulong> selector)
    {
        ulong total = 0;
        foreach (var layer in layers) total = checked(total + selector(layer));
        return total;
    }

    private sealed record CompositionRender(SicImage Image, ulong StaticWork, ulong DynamicWork,
        int Samples, int Nodes, int EstimatedBytes, string Identity, ImmutableArray<string> CanonicalForms);
}
