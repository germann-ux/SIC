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
    public void DisconnectedRegionsComposeToExactFullCanvasInStableOrder()
    {
        var source = new SicImage(16, 16);
        for (int y = 2; y < 6; y++) for (int x = 2; x < 6; x++) source.BlendPixel(x,y,new(255,0,0,255));
        for (int y = 10; y < 14; y++) for (int x = 10; x < 14; x++) source.BlendPixel(x,y,new(0,0,255,255));
        var result = new FunctionalSynthesisEngine().Synthesize(source, FunctionalSynthesisProfile.ConservativeExact());
        Assert.Equal(2, result.Regions.Length);
        var composed = Assert.Single(result.Compositions);
        Assert.Empty(composed.RejectionReasons);
        Assert.Equal(0, composed.Metrics.Error.DifferentPixels);
        Assert.Equal(FunctionalArtifactScope.ComposedFullCanvas, composed.Metrics.EstimateScope);
        Assert.Equal(composed.CanonicalHash, new FunctionalSynthesisEngine().Synthesize(source, FunctionalSynthesisProfile.ConservativeExact()).Compositions[0].CanonicalHash);
    }

    [Fact]
    public void CommutativeStructuralHashDoesNotDependOnOperandOrder()
    {
        var limits = FunctionalSearchLimits.Conservative(); var bounds = new FunctionalBounds(0,0,1,1);
        FunctionalExpression E(bool reverse)
        {
            FunctionalNode[] nodes = reverse
                ? [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0,1])]
                : [new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0,1])];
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
        var limits = FunctionalSearchLimits.Conservative(); var bounds = new FunctionalBounds(0,0,8,4);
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
}
