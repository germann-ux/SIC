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
        for (int y = 3; y < 13; y++) for (int x = 2; x < 14; x++) image.BlendPixel(x, y, new(1, 2, 3, 255));
        var snapshot = FunctionalRasterSnapshot.CopyFrom(image);
        var region = Assert.Single(new FunctionalRegionExtractor().Extract(snapshot, 1));
        var context = new FunctionalFitContext(region, snapshot, FunctionalSynthesisProfile.ConservativeExact(), default);
        IFunctionalFamily[] families = [new LineFamily(), new QuadraticCurveFamily(), new CircleSdfFamily()];
        Assert.All(families, family => { var fit = family.Fit(context); Assert.NotEmpty(fit.Expressions); Assert.InRange(fit.Iterations, 1, context.Profile.Limits.MaximumIterations); });
    }

    [Fact]
    public void ParetoFrontierUsesRawErrorBytesAndWork()
    {
        var region = FunctionalRegion.Create("r", new(0,0,1,1), [255]);
        var expression = FunctionalExpression.CreateValidated([new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, region.Bounds, FunctionalSearchLimits.Conservative());
        FunctionalCandidate Candidate(int bytes, long errors, ulong work) => new("f", region, expression, expression,
            FunctionalApplication.Fill(new(0,0,0,255)), new(bytes, FunctionalArtifactScope.SingleRegionFullCanvas,
                new(errors, errors, errors, (byte)errors, errors, errors), new(work, work, 1, 1), 1, 1, 0, TimeSpan.Zero), []);
        var frontier = FunctionalParetoFrontier.Create([Candidate(100, 0, 10), Candidate(101, 1, 11)]);
        Assert.Single(frontier);
    }
}
