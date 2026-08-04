using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Synthesis.Cost;
using SIC.Functional.Synthesis.Families;
using SIC.Functional.Synthesis.Analysis;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Tests;

public sealed class FamilyAndCostTests
{
    [Fact]
    public void ThreeFamiliesProduceBoundedQuantizableProposals()
    {
        var image = new SicImage(16, 16);
        for (int y = 1; y < 15; y++) for (int x = 1; x < 15; x++)
                if (x + y <= 15) image.BlendPixel(x, y, new(1, 2, 3, 255));
        var snapshot = FunctionalRasterSnapshot.CopyFrom(image);
        var region = Assert.Single(new FunctionalRegionExtractor().Extract(snapshot, 1));
        var context = new FunctionalFitContext(region, snapshot, FunctionalSynthesisProfile.ConservativeExact(), default);
        IFunctionalFamily[] families = [new LineFamily(), new QuadraticCurveFamily(), new CircleSdfFamily()];
        Assert.All(families, family => { var fit = family.Fit(context); Assert.NotEmpty(fit.Expressions); Assert.InRange(fit.Iterations, 1, context.Profile.Limits.MaximumIterations); });
    }

    [Fact]
    public void ParetoFrontierUsesRawErrorBytesAndWork()
    {
        var region = FunctionalRegion.Create("r", new(0, 0, 1, 1), [255]);
        var expression = FunctionalExpression.CreateValidated([new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, region.Bounds, FunctionalSearchLimits.Conservative());
        FunctionalCandidate Candidate(int bytes, long errors, ulong work) => new("f", region, expression, expression,
            FunctionalApplication.Fill(new(0, 0, 0, 255)), new(bytes, FunctionalArtifactScope.SingleRegionFullCanvas,
                new(errors, errors, errors, (byte)errors, errors, errors), new(2, 1, 0, 0),
                new(work, work, 1, 1), new(1, 1, 0, 0, 0), new(0, 0, 0, 0),
                "test", bytes + errors + (double)work, 1, 1, 0, TimeSpan.Zero), 1, []);
        var frontier = FunctionalParetoFrontier.Create([Candidate(100, 0, 10), Candidate(101, 1, 11)]);
        Assert.Single(frontier);
    }

    [Fact]
    public void AcceptedCandidateCarriesFiniteExplainableSizeErrorWorkComplexityAndRisk()
    {
        var image = new SicImage(32, 32);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx = x + .5f - 16, dy = y + .5f - 16;
                if (dx * dx + dy * dy <= 64) image.BlendPixel(x, y, new(4, 5, 6, 255));
            }
        var candidate = Assert.Single(new FunctionalSynthesisEngine().Synthesize(image,
            FunctionalSynthesisProfile.ConservativeExact()).Regions).ParetoFrontier
            .First(value => value.Family == "circle-sdf-v1");
        Assert.Equal("functional-cost-v1", candidate.Metrics.CostPolicyVersion);
        Assert.True(double.IsFinite(candidate.Metrics.WeightedScore));
        Assert.True(candidate.Metrics.EstimatedBytes > 0);
        Assert.Equal(0, candidate.Metrics.Error.DifferentPixels);
        Assert.True(candidate.Metrics.CompileWork.StaticUnits >= (ulong)candidate.Metrics.Complexity.Nodes);
        Assert.True(candidate.Metrics.RenderWork.StaticUnits >= candidate.Metrics.RenderWork.DynamicUnits);
        Assert.Equal(candidate.QuantizedExpression.Nodes.Length, candidate.Metrics.Complexity.Nodes);
        Assert.All(candidate.QuantizedExpression.Nodes.Where(node => node.Opcode == FunctionalOpcode.Constant), node =>
        {
            double units = node.Immediate / FunctionalSynthesisProfile.ConservativeExact().QuantizationStep;
            Assert.Equal(Math.Round(units, MidpointRounding.ToEven), units, 5);
        });
    }

    [Fact]
    public void ExactAndLossyQualityModesRemainSeparate()
    {
        var exact = FunctionalSynthesisProfile.ConservativeExact();
        var lossy = FunctionalSynthesisProfile.ConservativeLossy(8, .1);
        var zero = new FunctionalErrorVector(0, 0, 0, 0, 0, 0);
        var bounded = new FunctionalErrorVector(1, .01, 1, 4, .01, .01);
        Assert.True(FunctionalCostEvaluator.MeetsQuality(zero, exact));
        Assert.False(FunctionalCostEvaluator.MeetsQuality(bounded, exact));
        Assert.True(FunctionalCostEvaluator.MeetsQuality(bounded, lossy));
        Assert.Throws<ArgumentException>(() => FunctionalSynthesisProfile.Create(
            FunctionalSearchLimits.Conservative(), FunctionalQualityMode.Exact, 1, 0));
    }
}
