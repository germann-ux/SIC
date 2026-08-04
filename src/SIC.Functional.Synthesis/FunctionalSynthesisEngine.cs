using System.Collections.Immutable;
using System.Diagnostics;
using SIC.Contracts.Models;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Core;
using SIC.Functional.Rendering;
using SIC.Functional.Synthesis.Analysis;
using SIC.Functional.Synthesis.Cost;
using SIC.Functional.Synthesis.Composition;
using SIC.Functional.Synthesis.Families;
using SIC.Functional.Synthesis.Fitting;
using SIC.Rendering;
using FunctionalRenderWorkCounter = SIC.Functional.Rendering.FunctionalRenderWorkCounter;

namespace SIC.Functional.Synthesis;

public sealed class FunctionalSynthesisEngine
{
    private readonly IReadOnlyList<IFunctionalFamily> _families;
    public FunctionalSynthesisEngine(IEnumerable<IFunctionalFamily>? families = null) =>
        _families = (families ?? [new LineFamily(), new QuadraticCurveFamily(), new CircleSdfFamily(), new RectangleSdfFamily(), new SegmentSdfFamily()])
            .OrderBy(family => family.Name, StringComparer.Ordinal).ToArray();

    public FunctionalSynthesisResult Synthesize(SicImage source, FunctionalSynthesisProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(profile);
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = FunctionalRasterSnapshot.CopyFrom(source);
        var regions = new FunctionalRegionExtractor().Extract(snapshot, profile.Limits.MaximumRegions);
        var reports = ImmutableArray.CreateBuilder<FunctionalRegionReport>();
        bool limitReached = false;
        foreach (var region in regions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var accepted = new List<FunctionalCandidate>();
            var reasons = new List<string>();
            int explored = 0, pruned = 0, iterations = 0;
            foreach (var family in _families.Take(profile.Limits.MaximumFamiliesPerRegion))
            {
                if (explored >= profile.Limits.MaximumCandidates) { limitReached = true; break; }
                if (iterations >= profile.Limits.MaximumIterations) { limitReached = true; break; }
                var fit = family.Fit(new(region, snapshot, profile, cancellationToken));
                if (fit.Iterations < 0) throw new InvalidOperationException("A family reported negative work.");
                iterations = Math.Min(profile.Limits.MaximumIterations, checked(iterations + fit.Iterations));
                reasons.AddRange(fit.RejectionReasons.Select(reason => $"{family.Name}:{reason}"));
                var optimizer = new BoundedParameterOptimizer();
                var quantized = optimizer.QuantizeWithinBudget(fit.Expressions, profile.QuantizationStep,
                    Math.Min(profile.Limits.MaximumCandidates - explored, profile.Limits.MaximumIterations), cancellationToken, out _);
                foreach (var expression in fit.Expressions.Zip(quantized, (raw, value) => (raw, value)))
                {
                    if (explored >= profile.Limits.MaximumCandidates) { limitReached = true; break; }
                    explored++;
                    var compile = FunctionalExpressionCompiler.Compile(expression.value);
                    if (!compile.Success)
                    {
                        pruned++; reasons.AddRange(compile.Errors.Select(error => $"{family.Name}:{error.Code}")); continue;
                    }
                    var counter = new FunctionalRenderWorkCounter();
                    var watch = Stopwatch.StartNew();
                    var rendered = new FunctionalRasterizer().RasterizeMask(snapshot.Width, snapshot.Height, compile.Expression,
                        FunctionalApplication.Fill(RegionColor(snapshot, region)), FunctionalCoveragePolicy.BinaryPixelCenter, counter);
                    watch.Stop();
                    var error = FunctionalQualityEvaluator.CompareRegion(snapshot, rendered, region);
                    ulong staticWork = checked((ulong)region.Bounds.Width * (ulong)region.Bounds.Height * (ulong)compile.Expression.NodeCount);
                    var metrics = new FunctionalCandidateMetrics(FunctionalCostEvaluator.EstimateSingleRegionFullCanvas(expression.value),
                        FunctionalArtifactScope.SingleRegionFullCanvas, error,
                        new(staticWork, counter.DynamicUnits, counter.EvaluatedSamples, counter.EvaluatedNodes), iterations, explored, pruned, watch.Elapsed);
                    var candidate = new FunctionalCandidate(family.Name, region, expression.raw, expression.value,
                        FunctionalApplication.Fill(RegionColor(snapshot, region)), metrics, ImmutableArray<string>.Empty);
                    if (FunctionalCostEvaluator.MeetsQuality(candidate, profile)) accepted.Add(candidate);
                    else { pruned++; reasons.Add($"{family.Name}:QualityLimit"); }
                }
            }
            reports.Add(new(region.Id, explored, pruned, iterations, FunctionalParetoFrontier.Create(accepted).ToImmutableArray(), reasons.ToImmutableArray()));
        }
        var completedReports = reports.ToImmutable();
        var compositions = ImmutableArray<FunctionalCompositionResult>.Empty;
        if (completedReports.Length > 0 && completedReports.Length <= profile.Limits.MaximumCompositionDepth &&
            completedReports.All(report => !report.ParetoFrontier.IsEmpty))
        {
            var layers = completedReports.Select(report => report.ParetoFrontier[0]);
            compositions = [new FunctionalCandidateComposer().Compose(snapshot, layers, profile, cancellationToken)];
        }
        return new(completedReports, compositions, limitReached);
    }

    private static SicColor RegionColor(FunctionalRasterSnapshot source, FunctionalRegion region)
    {
        for (int local = 0; local < region.CoverageMask.Length; local++)
            if (region.CoverageMask[local] != 0)
            {
                int x = region.Bounds.X + local % region.Bounds.Width, y = region.Bounds.Y + local / region.Bounds.Width;
                int index = checked(((y * (int)source.Width) + x) * 4);
                return new(source.Pixels[index], source.Pixels[index + 1], source.Pixels[index + 2], source.Pixels[index + 3]);
            }
        throw new InvalidOperationException("A functional region cannot have empty coverage.");
    }
}
