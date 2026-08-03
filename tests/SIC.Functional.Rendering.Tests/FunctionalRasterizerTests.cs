using SIC.Contracts.Models;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;

namespace SIC.Functional.Rendering.Tests;

public sealed class FunctionalRasterizerTests
{
    [Fact]
    public void CenteredIntegerCircleAndClippedBoundsMatchGoldenMask()
    {
        FunctionalNode[] nodes = [
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1), new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,2,3,4])];
        var source = FunctionalExpression.CreateValidated(nodes, [], 5, FunctionalValueType.Scalar, new FunctionalBounds(-2, 0, 6, 4), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(source).Expression;
        var counter = new FunctionalRenderWorkCounter();
        var image = new FunctionalRasterizer().RasterizeMask(4, 4, compiled, FunctionalApplication.Fill(new SicColor(255, 0, 0, 255)), FunctionalCoveragePolicy.BinaryPixelCenter, counter);
        byte[] expectedAlpha = [0,0,0,0, 0,255,255,0, 0,255,255,0, 0,0,0,0];
        Assert.Equal(expectedAlpha, Enumerable.Range(0, 16).Select(i => image.Pixels[i * 4 + 3]).ToArray());
        Assert.Equal((ulong)16 * (ulong)nodes.Length, counter.DynamicUnits);
    }

    [Fact]
    public void ImplicitHalfPlaneIsRepeatable()
    {
        FunctionalNode[] nodes = [new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.Subtract, FunctionalValueType.Scalar, [0,1])];
        var expression = FunctionalExpression.CreateValidated(nodes, [], 2, FunctionalValueType.Scalar, new FunctionalBounds(0,0,4,2), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        byte[] Render() => new FunctionalRasterizer().RasterizeMask(4, 2, compiled, FunctionalApplication.Fill(new SicColor(1,2,3,255)), FunctionalCoveragePolicy.BinaryPixelCenter, new()).Pixels.ToArray();
        Assert.Equal(Render(), Render());
    }
}
