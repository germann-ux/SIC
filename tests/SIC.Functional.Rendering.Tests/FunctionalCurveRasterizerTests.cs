using SIC.Contracts.Models;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;
using System.Security.Cryptography;

namespace SIC.Functional.Rendering.Tests;

public sealed class FunctionalCurveRasterizerTests
{
    [Fact]
    public void FixedSamplingCurveAndAntialiasingAreByteRepeatable()
    {
        FunctionalNode[] nodes = [new(FunctionalOpcode.InputT,FunctionalValueType.Scalar),new(FunctionalOpcode.Constant,FunctionalValueType.Scalar,immediate:7),
            new(FunctionalOpcode.Multiply,FunctionalValueType.Scalar,[0,1]),new(FunctionalOpcode.MakeVec2,FunctionalValueType.Vec2,[2,2])];
        var expression = FunctionalExpression.CreateValidated(nodes, [], 3, FunctionalValueType.Vec2, new(0, 0, 8, 8), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        byte[] Render() => new FunctionalRasterizer().RasterizeCurve(8, 8, compiled, FunctionalApplication.Stroke(new SicColor(10, 20, 30, 255), 1),
            FunctionalCoveragePolicy.FixedFourSamples, 16, new()).Pixels.ToArray();
        var first = Render(); Assert.Equal(first, Render());
        Assert.Contains(first.Where((_, index) => index % 4 == 3), alpha => alpha is > 0 and < 255);
    }

    [Fact]
    public void MaskFourSampleCoverageUsesFixedRationalOffsets()
    {
        FunctionalNode[] nodes = [new(FunctionalOpcode.InputX,FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant,FunctionalValueType.Scalar,immediate:.5f),new(FunctionalOpcode.Subtract,FunctionalValueType.Scalar,[0,1])];
        var expression = FunctionalExpression.CreateValidated(nodes, [], 2, FunctionalValueType.Scalar, new(0, 0, 2, 1), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        var image = new FunctionalRasterizer().RasterizeMask(2, 1, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)), FunctionalCoveragePolicy.FixedFourSamples, new());
        Assert.Equal((byte)128, image.Pixels[3]); Assert.Equal((byte)0, image.Pixels[7]);
    }

    [Fact]
    public void CurveBudgetIsRejectedBeforePixelTraversal()
    {
        FunctionalNode[] nodes = [new(FunctionalOpcode.InputT, FunctionalValueType.Scalar), new(FunctionalOpcode.MakeVec2, FunctionalValueType.Vec2, [0, 0])];
        var limits = new FunctionalSearchLimits(8, 8, 0, 10);
        var expression = FunctionalExpression.CreateValidated(nodes, [], 1, FunctionalValueType.Vec2, new(-100, -100, 200, 200), limits);
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        Assert.Throws<InvalidOperationException>(() => new FunctionalRasterizer().RasterizeCurve(8, 8, compiled, FunctionalApplication.Stroke(new(1, 2, 3, 255), 1),
            FunctionalCoveragePolicy.BinaryPixelCenter, 16, new()));
    }

    [Fact]
    public void HorizontalDiagonalAndDegenerateCurveGoldensAreStable()
    {
        string Horizontal() => RenderHash((t, seven, four) => [
            t, seven,
            new(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [0,1]),
            four,
            new(FunctionalOpcode.MakeVec2, FunctionalValueType.Vec2, [2,3])], 4, 1);
        string Diagonal() => RenderHash((t, seven, _) => [
            t, seven,
            new(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [0,1]),
            new(FunctionalOpcode.MakeVec2, FunctionalValueType.Vec2, [2,2])], 3, 1);
        string Degenerate() => RenderHash((_, _, four) => [
            four,
            new(FunctionalOpcode.MakeVec2, FunctionalValueType.Vec2, [0,0])], 1, 2);
        var actual = new[] { Horizontal(), Diagonal(), Degenerate() };
        Assert.Equal([
            "ba48714259ebd2db0cead20df50d010148ee4bde2a1f15aef5954cdaf803e068",
            "cfe5cf31bcb555ac36287f18de0dfe5f421c30c493526e108f688912df6bc00f",
            "4071b748b0a1b459e14b3f776ba712501479c50c565e32b47aa0e90040facf5c"], actual);

        static string RenderHash(Func<FunctionalNode, FunctionalNode, FunctionalNode, FunctionalNode[]> factory,
            ushort root, float strokeWidth)
        {
            var t = new FunctionalNode(FunctionalOpcode.InputT, FunctionalValueType.Scalar);
            var seven = new FunctionalNode(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 7);
            var four = new FunctionalNode(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 4);
            var nodes = factory(t, seven, four);
            var expression = FunctionalExpression.CreateValidated(nodes, [], root, FunctionalValueType.Vec2,
                new(0, 0, 8, 8), FunctionalSearchLimits.Conservative());
            var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
            var image = new FunctionalRasterizer().RasterizeCurve(8, 8, compiled,
                FunctionalApplication.Stroke(new(100, 120, 140, 255), strokeWidth),
                FunctionalCoveragePolicy.FixedFourSamples, 16, new());
            return Convert.ToHexString(SHA256.HashData(image.Pixels)).ToLowerInvariant();
        }
    }
}
