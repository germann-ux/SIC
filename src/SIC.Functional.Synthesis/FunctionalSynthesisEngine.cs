using System.Collections.Immutable;
using System.Diagnostics;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Core;
using SIC.Functional.Rendering;
using SIC.Functional.Synthesis.Analysis;
using SIC.Functional.Synthesis.Composition;
using SIC.Functional.Synthesis.Cost;
using SIC.Functional.Synthesis.Families;
using SIC.Functional.Synthesis.Fitting;
using SIC.Rendering;
using RenderingWorkCounter = SIC.Functional.Rendering.FunctionalRenderWorkCounter;

namespace SIC.Functional.Synthesis;

public sealed class FunctionalSynthesisEngine
{
    private const double MinimumResidualErrorPerByte = 0.01;
    private readonly IReadOnlyList<IFunctionalFamily> _families;

    public FunctionalSynthesisEngine(IEnumerable<IFunctionalFamily>? families = null) =>
        _families = (families ??
            [new LineFamily(), new QuadraticCurveFamily(), new CircleSdfFamily(), new RectangleSdfFamily(), new SegmentSdfFamily()])
            .OrderBy(family => family.Name, StringComparer.Ordinal).ToArray();

    public FunctionalSynthesisResult Synthesize(SicImage source, FunctionalSynthesisProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(profile);
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = FunctionalRasterSnapshot.CopyFrom(source);
        int extractionLimit = profile.Limits.MaximumRegions == int.MaxValue
            ? int.MaxValue
            : profile.Limits.MaximumRegions + 1;
        var extracted = new FunctionalRegionExtractor().ExtractAnalyzed(snapshot, extractionLimit);
        bool limitReached = extracted.Count > profile.Limits.MaximumRegions;
        var reports = ImmutableArray.CreateBuilder<FunctionalRegionReport>();

        foreach (var analysis in extracted.Take(profile.Limits.MaximumRegions))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (analysis.ColorClassification != FunctionalRegionColorClassification.MonochromeExact)
            {
                reports.Add(new(analysis.Region.Id, 0, 1, 0, [],
                    [ColorRejectionReason(analysis.ColorClassification)]));
                continue;
            }
            if (analysis.Region.CoverageMask.IndexOf((byte)0) < 0)
            {
                reports.Add(new(analysis.Region.Id, 0, 1, 0, [], ["PreferExactFillRect"]));
                continue;
            }

            var accepted = new List<FunctionalCandidate>();
            var evaluated = new List<EvaluatedCandidate>();
            var reasons = new List<string>();
            var pruner = new FunctionalCandidatePruner();
            int explored = 0, pruned = 0, iterations = 0;

            foreach (var family in _families.Take(profile.Limits.MaximumFamiliesPerRegion))
            {
                if (explored >= profile.Limits.MaximumCandidates || iterations >= profile.Limits.MaximumIterations)
                {
                    limitReached = true;
                    break;
                }

                var context = new FunctionalFitContext(analysis.Region, snapshot, profile, cancellationToken);
                FunctionalFitResult fit = family.Fit(context);
                if (fit.Iterations < 0) throw new InvalidOperationException("A family reported negative work.");
                if (fit.Iterations > profile.Limits.MaximumIterations - iterations) limitReached = true;
                iterations = Math.Min(profile.Limits.MaximumIterations, checked(iterations + fit.Iterations));
                reasons.AddRange(fit.RejectionReasons.Select(reason => $"{family.Name}:{reason}"));

                int remainingIterations = profile.Limits.MaximumIterations - iterations;
                int remainingCandidates = profile.Limits.MaximumCandidates - explored;
                if (fit.Proposals.Count == 0 || remainingIterations == 0 || remainingCandidates == 0) continue;

                var optimizer = new BoundedParameterOptimizer();
                var quantized = optimizer.OptimizeWithinBudget(fit.Proposals, profile.QuantizationStep,
                    Math.Min(remainingIterations, remainingCandidates), cancellationToken,
                    proposal => FitObjective(analysis.Region, proposal), out int optimizationIterations);
                iterations = checked(iterations + optimizationIterations);

                foreach (var proposal in quantized)
                {
                    if (explored >= profile.Limits.MaximumCandidates)
                    {
                        limitReached = true;
                        break;
                    }
                    string hash = ProposalHash(proposal);
                    if (!pruner.TryAccept(hash))
                    {
                        pruned++;
                        reasons.Add($"{family.Name}:DuplicateCanonicalHash");
                        continue;
                    }

                    var result = EvaluateProposal(snapshot, analysis, family.Name, proposal, profile,
                        iterations, ++explored, pruned, cancellationToken);
                    if (result is null)
                    {
                        pruned++;
                        reasons.Add($"{family.Name}:CompilationRejected");
                        continue;
                    }
                    evaluated.Add(result);
                    if (FunctionalCostEvaluator.MeetsQuality(result.Candidate.Metrics.Error, profile))
                        accepted.Add(result.Candidate);
                    else
                    {
                        pruned++;
                        reasons.Add($"{family.Name}:QualityLimit");
                    }
                }
            }

            if (evaluated.Count > 1 && explored < profile.Limits.MaximumCandidates &&
                iterations < profile.Limits.MaximumIterations)
            {
                var bestSimple = evaluated.OrderBy(value => value.Candidate.Metrics.Error.DifferentPixels)
                    .ThenBy(value => value.Candidate.Metrics.WeightedScore)
                    .ThenBy(value => value.Hash, StringComparer.Ordinal).First();
                var residual = FunctionalResidualAnalyzer.Analyze(analysis.Region, bestSimple.Raster);
                if (residual.DifferentPixels > 0)
                    EnumerateBooleanCompositions(snapshot, analysis, evaluated, bestSimple, profile, pruner,
                        accepted, reasons, ref explored, ref pruned, ref iterations, ref limitReached,
                        cancellationToken);
            }

            reports.Add(new(analysis.Region.Id, explored, pruned, iterations,
                FunctionalParetoFrontier.Create(accepted).ToImmutableArray(), reasons.ToImmutableArray()));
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

    private static EvaluatedCandidate? EvaluateProposal(FunctionalRasterSnapshot snapshot,
        FunctionalRegionAnalysis analysis, string family, FunctionalFitProposal proposal,
        FunctionalSynthesisProfile profile, int iterations, int explored, int pruned,
        CancellationToken cancellationToken, int compositionNodes = 0)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compile = FunctionalExpressionCompiler.Compile(proposal.Expression);
        if (!compile.Success) return null;
        var application = proposal.ApplicationMode == FunctionalApplicationMode.FillMask
            ? FunctionalApplication.Fill(analysis.RepresentativeColor)
            : FunctionalApplication.Stroke(analysis.RepresentativeColor, proposal.StrokeWidth);
        var counter = new RenderingWorkCounter();
        var watch = Stopwatch.StartNew();
        SicImage rendered;
        ulong staticWork;
        if (proposal.ApplicationMode == FunctionalApplicationMode.FillMask)
        {
            staticWork = FunctionalRenderWorkEstimator.EstimateMask(snapshot.Width, snapshot.Height,
                compile.Expression, FunctionalCoveragePolicy.BinaryPixelCenter, out _);
            rendered = new FunctionalRasterizer().RasterizeMask(snapshot.Width, snapshot.Height,
                compile.Expression, application, FunctionalCoveragePolicy.BinaryPixelCenter, counter);
        }
        else
        {
            staticWork = FunctionalRenderWorkEstimator.EstimateCurve(snapshot.Width, snapshot.Height,
                compile.Expression, FunctionalCoveragePolicy.BinaryPixelCenter, proposal.CurveSubdivisions, out _);
            rendered = new FunctionalRasterizer().RasterizeCurve(snapshot.Width, snapshot.Height,
                compile.Expression, application, FunctionalCoveragePolicy.BinaryPixelCenter,
                proposal.CurveSubdivisions, counter);
        }
        watch.Stop();
        var error = FunctionalQualityEvaluator.CompareRegion(snapshot, rendered, analysis.Region);
        int estimatedBytes = FunctionalCostEvaluator.EstimateSingleRegionFullCanvas(proposal.Expression);
        var renderWork = new FunctionalRenderWork(staticWork, counter.DynamicUnits,
            counter.EvaluatedSamples, counter.EvaluatedNodes);
        var metrics = FunctionalCostEvaluator.CreateMetrics(proposal.Expression, compile.Expression,
            estimatedBytes, FunctionalArtifactScope.SingleRegionFullCanvas, error, renderWork,
            profile.CostPolicy, iterations, explored, pruned, watch.Elapsed, compositionNodes);
        var candidate = new FunctionalCandidate(family, analysis.Region, proposal.Expression,
            proposal.Expression, application, metrics, proposal.CurveSubdivisions, []);
        return new(candidate, rendered, ProposalHash(proposal));
    }

    private static void EnumerateBooleanCompositions(FunctionalRasterSnapshot snapshot,
        FunctionalRegionAnalysis analysis, IReadOnlyList<EvaluatedCandidate> evaluated,
        EvaluatedCandidate bestSimple, FunctionalSynthesisProfile profile, FunctionalCandidatePruner pruner,
        ICollection<FunctionalCandidate> accepted, ICollection<string> reasons, ref int explored,
        ref int pruned, ref int iterations, ref bool limitReached, CancellationToken cancellationToken)
    {
        var scalar = evaluated.Where(value => value.Candidate.Application.Mode == FunctionalApplicationMode.FillMask)
            .OrderBy(value => value.Candidate.Metrics.Error.DifferentPixels)
            .ThenBy(value => value.Candidate.Metrics.WeightedScore)
            .ThenBy(value => value.Hash, StringComparer.Ordinal)
            .Take(12).ToArray();
        var plans = new List<CompositionPlan>();
        for (int leftIndex = 0; leftIndex < scalar.Length; leftIndex++)
            for (int rightIndex = 0; rightIndex < scalar.Length; rightIndex++)
            {
                if (leftIndex == rightIndex) continue;
                plans.Add(new(leftIndex, rightIndex, FunctionalBooleanOperation.Difference,
                    EstimateBooleanMismatch(analysis.Region, scalar[leftIndex].Raster,
                        scalar[rightIndex].Raster, FunctionalBooleanOperation.Difference)));
                if (leftIndex < rightIndex)
                {
                    plans.Add(new(leftIndex, rightIndex, FunctionalBooleanOperation.Union,
                        EstimateBooleanMismatch(analysis.Region, scalar[leftIndex].Raster,
                            scalar[rightIndex].Raster, FunctionalBooleanOperation.Union)));
                    plans.Add(new(leftIndex, rightIndex, FunctionalBooleanOperation.Intersection,
                        EstimateBooleanMismatch(analysis.Region, scalar[leftIndex].Raster,
                            scalar[rightIndex].Raster, FunctionalBooleanOperation.Intersection)));
                }
            }
        foreach (var plan in plans.OrderBy(value => value.EstimatedDifferentPixels)
                     .ThenBy(value => value.Operation)
                     .ThenBy(value => scalar[value.LeftIndex].Hash, StringComparer.Ordinal)
                     .ThenBy(value => scalar[value.RightIndex].Hash, StringComparer.Ordinal))
        {
            int leftIndex = plan.LeftIndex, rightIndex = plan.RightIndex;
            var operation = plan.Operation;
            cancellationToken.ThrowIfCancellationRequested();
            if (explored >= profile.Limits.MaximumCandidates || iterations >= profile.Limits.MaximumIterations)
            {
                limitReached = true;
                return;
            }
            iterations++;
            FunctionalExpression expression;
            try
            {
                expression = FunctionalExpressionComposer.Compose(
                    scalar[leftIndex].Candidate.QuantizedExpression,
                    scalar[rightIndex].Candidate.QuantizedExpression, operation);
            }
            catch (Exception exception) when (exception is ArgumentException or OverflowException)
            {
                pruned++;
                reasons.Add($"compose-{operation}:StructuralLimit");
                continue;
            }
            var proposal = FunctionalFitProposal.Mask(expression);
            string hash = ProposalHash(proposal);
            if (!pruner.TryAccept(hash))
            {
                pruned++;
                continue;
            }
            var composed = EvaluateProposal(snapshot, analysis, $"compose-{operation.ToString().ToLowerInvariant()}",
                proposal, profile, iterations, ++explored, pruned, cancellationToken,
                Math.Max(1, expression.Nodes.Length - scalar[leftIndex].Candidate.QuantizedExpression.Nodes.Length -
                    scalar[rightIndex].Candidate.QuantizedExpression.Nodes.Length));
            if (composed is null)
            {
                pruned++;
                continue;
            }
            long errorReduction = bestSimple.Candidate.Metrics.Error.DifferentPixels -
                composed.Candidate.Metrics.Error.DifferentPixels;
            int byteIncrease = Math.Max(1, composed.Candidate.Metrics.EstimatedBytes -
                bestSimple.Candidate.Metrics.EstimatedBytes);
            if (errorReduction <= 0 || errorReduction / (double)byteIncrease <= MinimumResidualErrorPerByte)
            {
                pruned++;
                reasons.Add($"compose-{operation}:ResidualEfficiency");
                continue;
            }
            if (FunctionalCostEvaluator.MeetsQuality(composed.Candidate.Metrics.Error, profile))
                accepted.Add(composed.Candidate);
            else
            {
                pruned++;
                reasons.Add($"compose-{operation}:QualityLimit:{composed.Candidate.Metrics.Error.DifferentPixels}");
            }
        }
    }

    private static int EstimateBooleanMismatch(FunctionalRegion region, SicImage left, SicImage right,
        FunctionalBooleanOperation operation)
    {
        int different = 0;
        for (int localY = 0; localY < region.Bounds.Height; localY++)
            for (int localX = 0; localX < region.Bounds.Width; localX++)
            {
                int x = region.Bounds.X + localX, y = region.Bounds.Y + localY;
                int pixel = checked((y * (int)left.Width + x) * 4);
                bool leftCovered = left.Pixels[pixel + 3] != 0, rightCovered = right.Pixels[pixel + 3] != 0;
                bool combined = operation switch
                {
                    FunctionalBooleanOperation.Union => leftCovered || rightCovered,
                    FunctionalBooleanOperation.Intersection => leftCovered && rightCovered,
                    FunctionalBooleanOperation.Difference => leftCovered && !rightCovered,
                    _ => throw new ArgumentOutOfRangeException(nameof(operation))
                };
                bool expected = region.CoverageMask[localY * region.Bounds.Width + localX] != 0;
                if (combined != expected) different++;
            }
        return different;
    }

    private static double FitObjective(FunctionalRegion region, FunctionalFitProposal proposal)
    {
        if (proposal.ApplicationMode == FunctionalApplicationMode.StrokeCurve) return 0;
        var compile = FunctionalExpressionCompiler.Compile(proposal.Expression);
        if (!compile.Success || compile.Expression.OutputType != FunctionalValueType.Scalar)
            return double.PositiveInfinity;
        var workspace = FunctionalEvaluator.CreateWorkspace(compile.Expression);
        long mismatches = 0;
        for (int localY = 0; localY < region.Bounds.Height; localY++)
            for (int localX = 0; localX < region.Bounds.Width; localX++)
            {
                bool expected = region.CoverageMask[localY * region.Bounds.Width + localX] != 0;
                bool actual = FunctionalEvaluator.EvaluateValue(compile.Expression, workspace,
                    region.Bounds.X + localX + .5f, region.Bounds.Y + localY + .5f) <= 0;
                if (expected != actual) mismatches++;
            }
        return mismatches;
    }

    private static string ProposalHash(FunctionalFitProposal proposal) =>
        FunctionalExpressionComposer.CanonicalHash(proposal.Expression) +
        $"|{proposal.ApplicationMode}|{proposal.StrokeWidth:R}|{proposal.CurveSubdivisions}";

    private static string ColorRejectionReason(FunctionalRegionColorClassification classification) => classification switch
    {
        FunctionalRegionColorClassification.VariableAlpha => "AlphaVariableUnsupported",
        FunctionalRegionColorClassification.GradientCandidate => "GradientCandidateNotImplemented",
        FunctionalRegionColorClassification.VariableColorUnsupported => "VariableColorUnsupported",
        _ => throw new ArgumentOutOfRangeException(nameof(classification))
    };

    private sealed record EvaluatedCandidate(FunctionalCandidate Candidate, SicImage Raster, string Hash);
    private sealed record CompositionPlan(int LeftIndex, int RightIndex, FunctionalBooleanOperation Operation,
        int EstimatedDifferentPixels);
}
