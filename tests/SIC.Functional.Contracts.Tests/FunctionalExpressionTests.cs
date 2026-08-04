using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using Xunit;

namespace SIC.Functional.Contracts.Tests;

public sealed class FunctionalExpressionTests
{
    [Fact]
    public void FactoryCopiesProducerCollectionsAndRejectsNonFiniteParameters()
    {
        var nodes = new List<FunctionalNode> { new(FunctionalOpcode.InputX, FunctionalValueType.Scalar) };
        var expression = FunctionalExpression.CreateValidated(nodes, Array.Empty<float>(), 0, FunctionalValueType.Scalar,
            new FunctionalBounds(0, 0, 1, 1), FunctionalSearchLimits.Conservative());
        nodes.Clear();
        Assert.Single(expression.Nodes);
        Assert.Throws<ArgumentException>(() => FunctionalExpression.CreateValidated(expression.Nodes, [float.NaN], 0,
            FunctionalValueType.Scalar, expression.EvaluationBounds, expression.Limits));
    }

    [Fact]
    public void FactoryRejectsDefaultBoundsThatBypassTheStructConstructor()
    {
        Assert.Throws<ArgumentException>(() => FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 0)], [], 0,
            FunctionalValueType.Scalar, default, FunctionalSearchLimits.Conservative()));
    }
}
