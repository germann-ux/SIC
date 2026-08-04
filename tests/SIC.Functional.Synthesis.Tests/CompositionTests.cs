using SIC.Contracts.Models;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Synthesis.Composition;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Tests;

public sealed class CompositionTests
{
    [Fact]
    public void DisconnectedCirclesComposeToExactFullCanvasInStableOrder()
    {
        var source = new SicImage(32, 16);
        DrawCircle(source, 8, 8, 4, new(255, 0, 0, 255));
        DrawCircle(source, 24, 8, 4, new(0, 0, 255, 255));
        var result = new FunctionalSynthesisEngine().Synthesize(source, FunctionalSynthesisProfile.ConservativeExact());
        Assert.Equal(2, result.Regions.Length);
        var composed = Assert.Single(result.Compositions);
        Assert.Empty(composed.RejectionReasons);
        Assert.Equal(0, composed.Metrics.Error.DifferentPixels);
        Assert.Equal(FunctionalArtifactScope.ComposedFullCanvas, composed.Metrics.EstimateScope);
        Assert.Equal(composed.CanonicalHash, new FunctionalSynthesisEngine().Synthesize(source, FunctionalSynthesisProfile.ConservativeExact()).Compositions[0].CanonicalHash);
    }

    [Fact]
    public void PerforatedCircleUsesResidualDifferenceWithinBudget()
    {
        var source = new SicImage(32, 32);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx = x + .5f - 16, dy = y + .5f - 16, distanceSquared = dx * dx + dy * dy;
                if (distanceSquared <= 100 && distanceSquared >= 25)
                    source.BlendPixel(x, y, new(20, 40, 60, 255));
            }
        var result = new FunctionalSynthesisEngine().Synthesize(source, FunctionalSynthesisProfile.ConservativeExact());
        var report = Assert.Single(result.Regions);
        Assert.True(report.ParetoFrontier.Any(candidate => candidate.Family == "compose-difference" &&
            candidate.Metrics.Error.DifferentPixels == 0), string.Join(";", report.RejectionReasons) +
            $" explored={report.ExploredCandidates} iterations={report.SearchIterations}");
        Assert.InRange(report.ExploredCandidates, 1, FunctionalSearchLimits.Conservative().MaximumCandidates);
    }

    [Fact]
    public void OverlappingCirclesUseCanonicalUnionWithinOneRegion()
    {
        var source = new SicImage(32, 24);
        var color = new SicColor(70, 80, 90, 255);
        DrawCircle(source, 11, 12, 6, color);
        DrawCircle(source, 19, 12, 6, color);
        var report = Assert.Single(new FunctionalSynthesisEngine().Synthesize(source,
            FunctionalSynthesisProfile.ConservativeExact()).Regions);
        Assert.True(report.ParetoFrontier.Any(candidate => candidate.Family == "compose-union" &&
            candidate.Metrics.Error.DifferentPixels == 0), string.Join(';', report.RejectionReasons));
        Assert.Equal(report.ParetoFrontier.Select(candidate => candidate.Family),
            new FunctionalSynthesisEngine().Synthesize(source,
                FunctionalSynthesisProfile.ConservativeExact()).Regions[0].ParetoFrontier.Select(candidate => candidate.Family));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void CandidateLimitsAreHardAtBoundaryValues(int maximumCandidates)
    {
        var source = new SicImage(24, 24);
        for (int y = 0; y < 24; y++)
            for (int x = 0; x < 24; x++)
            {
                float dx = x + .5f - 12, dy = y + .5f - 12, d = dx * dx + dy * dy;
                if (d <= 64 && d >= 16) source.BlendPixel(x, y, new(1, 2, 3, 255));
            }
        var limits = new FunctionalSearchLimits(128, 32, 32, 50_000_000,
            maximumCandidates: maximumCandidates, maximumIterations: 64);
        var profile = FunctionalSynthesisProfile.Create(limits, FunctionalQualityMode.Exact, 0, 0);
        var result = new FunctionalSynthesisEngine().Synthesize(source, profile);
        var report = Assert.Single(result.Regions);
        Assert.InRange(report.ExploredCandidates, 0, maximumCandidates);
        Assert.InRange(report.SearchIterations, 0, limits.MaximumIterations);
        Assert.True(result.LimitsReached);
    }

    [Fact]
    public void CommutativeStructuralHashDoesNotDependOnOperandOrder()
    {
        var limits = FunctionalSearchLimits.Conservative(); var bounds = new FunctionalBounds(0, 0, 1, 1);
        FunctionalExpression E(bool reverse)
        {
            FunctionalNode[] nodes = reverse
                ? [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0, 1])]
                : [new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0, 1])];
            return FunctionalExpression.CreateValidated(nodes, [], 2, FunctionalValueType.Scalar, bounds, limits);
        }
        Assert.Equal(FunctionalExpressionComposer.CanonicalHash(E(false)), FunctionalExpressionComposer.CanonicalHash(E(true)));
        var pruner = new FunctionalCandidatePruner();
        Assert.True(pruner.TryAccept(FunctionalExpressionComposer.CanonicalHash(E(false))));
        Assert.False(pruner.TryAccept(FunctionalExpressionComposer.CanonicalHash(E(true))));
    }

    [Fact]
    public void HardBooleanOperationsUseMinMaxAndNegationSemantics()
    {
        var limits = FunctionalSearchLimits.Conservative(); var bounds = new FunctionalBounds(0, 0, 8, 4);
        FunctionalExpression Circle(float cx)
        {
            FunctionalNode[] nodes = [new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
                new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: cx), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2),
                new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,2,3,4])];
            return FunctionalExpression.CreateValidated(nodes, [], 5, FunctionalValueType.Scalar, bounds, limits);
        }
        var left = Circle(2);
        var right = Circle(5);
        var union = FunctionalExpressionComposer.Compose(left, right, FunctionalBooleanOperation.Union);
        var intersection = FunctionalExpressionComposer.Compose(left, right, FunctionalBooleanOperation.Intersection);
        var difference = FunctionalExpressionComposer.Compose(left, right, FunctionalBooleanOperation.Difference);
        Assert.Equal(FunctionalOpcode.Minimum, union.Nodes[union.RootNode].Opcode);
        Assert.Equal(FunctionalOpcode.Maximum, intersection.Nodes[intersection.RootNode].Opcode);
        Assert.Equal(FunctionalOpcode.Maximum, difference.Nodes[difference.RootNode].Opcode);
        Assert.Equal(FunctionalExpressionComposer.CanonicalHash(union), FunctionalExpressionComposer.CanonicalHash(union));
    }

    private static void DrawCircle(SicImage image, float cx, float cy, float radius, SicColor color)
    {
        for (int y = 0; y < (int)image.Height; y++)
            for (int x = 0; x < (int)image.Width; x++)
            {
                float dx = x + .5f - cx, dy = y + .5f - cy;
                if (dx * dx + dy * dy <= radius * radius) image.BlendPixel(x, y, color);
            }
    }
}
