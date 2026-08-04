using SIC.Contracts.Models;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;
using System.Security.Cryptography;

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
        byte[] expectedAlpha = [0, 0, 0, 0, 0, 255, 255, 0, 0, 255, 255, 0, 0, 0, 0, 0];
        Assert.Equal(expectedAlpha, Enumerable.Range(0, 16).Select(i => image.Pixels[i * 4 + 3]).ToArray());
        Assert.Equal((ulong)16 * (ulong)nodes.Length, counter.DynamicUnits);
    }

    [Fact]
    public void ImplicitHalfPlaneIsRepeatable()
    {
        FunctionalNode[] nodes = [new(FunctionalOpcode.InputX, FunctionalValueType.Scalar), new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2), new(FunctionalOpcode.Subtract, FunctionalValueType.Scalar, [0, 1])];
        var expression = FunctionalExpression.CreateValidated(nodes, [], 2, FunctionalValueType.Scalar, new FunctionalBounds(0, 0, 4, 2), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        byte[] Render() => new FunctionalRasterizer().RasterizeMask(4, 2, compiled, FunctionalApplication.Fill(new SicColor(1, 2, 3, 255)), FunctionalCoveragePolicy.BinaryPixelCenter, new()).Pixels.ToArray();
        Assert.Equal(Render(), Render());
    }

    [Fact]
    public void ReusedWorkCounterIsComparedPerRender()
    {
        var expression = FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, new(0, 0, 2, 2), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        var counter = new FunctionalRenderWorkCounter(); var rasterizer = new FunctionalRasterizer();
        rasterizer.RasterizeMask(2, 2, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)), FunctionalCoveragePolicy.BinaryPixelCenter, counter);
        rasterizer.RasterizeMask(2, 2, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)), FunctionalCoveragePolicy.BinaryPixelCenter, counter);
        Assert.Equal((ulong)8, counter.DynamicUnits);
    }

    [Fact]
    public void WorkLimitIsCheckedBeforeAllocatingLargeCanvas()
    {
        var limits = new FunctionalSearchLimits(8, 8, 0, 1);
        var expression = FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, new(0, 0, 8192, 8192), limits);
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        Assert.Throws<InvalidOperationException>(() => new FunctionalRasterizer().RasterizeMask(
            8192, 8192, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)),
            FunctionalCoveragePolicy.BinaryPixelCenter, new()));
    }

    [Fact]
    public void RasterSamplesReuseOneEvaluationWorkspace()
    {
        var expression = FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, new(0, 0, 128, 128), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        _ = new FunctionalRasterizer().RasterizeMask(128, 128, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)),
            FunctionalCoveragePolicy.BinaryPixelCenter, new());
        long before = GC.GetAllocatedBytesForCurrentThread();
        _ = new FunctionalRasterizer().RasterizeMask(128, 128, compiled, FunctionalApplication.Fill(new(1, 2, 3, 255)),
            FunctionalCoveragePolicy.BinaryPixelCenter, new());
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.InRange(allocated, 128L * 128 * 4, 768_000);
    }

    [Fact]
    public void MaskPrimitiveAndBooleanRgbaGoldensAreStable()
    {
        var bounds = new FunctionalBounds(0, 0, 8, 8);
        FunctionalExpression Build(params FunctionalNode[] nodes) => FunctionalExpression.CreateValidated(
            nodes, [], (ushort)(nodes.Length - 1), FunctionalValueType.Scalar, bounds,
            FunctionalSearchLimits.Conservative());

        var rectangle = Build(
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar),
            new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 4),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 4),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.RectangleSdf, FunctionalValueType.Scalar, [0, 1, 2, 3, 4, 5]));
        var segment = Build(
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar),
            new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 7),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 7),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: .75f),
            new(FunctionalOpcode.SegmentSdf, FunctionalValueType.Scalar, [0, 1, 2, 3, 4, 5, 6]));
        FunctionalNode[] circles = [
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar),
            new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 3),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 4),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2.5f),
            new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,2,3,4]),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 5),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 4),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2.5f),
            new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,6,7,8])];
        FunctionalExpression Boolean(FunctionalOpcode operation, bool difference = false)
        {
            var nodes = circles.ToList();
            if (difference)
            {
                nodes.Add(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 0));
                nodes.Add(new(FunctionalOpcode.Subtract, FunctionalValueType.Scalar, [10, 9]));
                nodes.Add(new(FunctionalOpcode.Maximum, FunctionalValueType.Scalar, [5, 11]));
            }
            else nodes.Add(new(operation, FunctionalValueType.Scalar, [5, 9]));
            return Build(nodes.ToArray());
        }

        var actual = new Dictionary<string, string>
        {
            ["rectangle"] = Hash(rectangle),
            ["segment"] = Hash(segment),
            ["union"] = Hash(Boolean(FunctionalOpcode.Minimum)),
            ["intersection"] = Hash(Boolean(FunctionalOpcode.Maximum)),
            ["difference"] = Hash(Boolean(FunctionalOpcode.Maximum, difference: true))
        };
        var expected = new Dictionary<string, string>
        {
            ["rectangle"] = "de5af72a0b52516901c5f1d78c9b2ba9ee3c0ba7c30891ad7470647fb0b38e6b",
            ["segment"] = "d5060d2527fcb4f8f8063c6a9aa20d97dd94e5e077217187b146e9319e557a89",
            ["union"] = "2daa0c4a9b9a63fa60dbf76ee4df7de5e08c47975948b1ccff9878cdf2212c64",
            ["intersection"] = "3d77eb5da92945213e163beb5c2f9bcf8cdb1d6771ffea91f4a90f6d3fb1f613",
            ["difference"] = "24084951239357d1555f463e24e836f83d210873669ac571df873dc55e2b96aa"
        };
        Assert.Equal(expected, actual);

        static string Hash(FunctionalExpression expression)
        {
            var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
            var image = new FunctionalRasterizer().RasterizeMask(8, 8, compiled,
                FunctionalApplication.Fill(new SicColor(12, 34, 56, 200)),
                FunctionalCoveragePolicy.BinaryPixelCenter, new());
            return Convert.ToHexString(SHA256.HashData(image.Pixels)).ToLowerInvariant();
        }
    }

    [Fact]
    public void InclusiveBoundaryAndStaticWorkMatchDynamicWork()
    {
        var expression = FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 0)], [], 0,
            FunctionalValueType.Scalar, new(0, 0, 1, 1), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        ulong staticWork = FunctionalRenderWorkEstimator.EstimateMask(1, 1, compiled,
            FunctionalCoveragePolicy.BinaryPixelCenter, out _);
        var counter = new FunctionalRenderWorkCounter();
        var image = new FunctionalRasterizer().RasterizeMask(1, 1, compiled,
            FunctionalApplication.Fill(new(1, 2, 3, 255)), FunctionalCoveragePolicy.BinaryPixelCenter, counter);
        Assert.Equal((byte)255, image.Pixels[3]);
        Assert.Equal(staticWork, counter.DynamicUnits);
    }

    [Fact]
    public void FourSampleMaskMatchesDeliberatelySlowReference()
    {
        FunctionalNode[] nodes = [
            new(FunctionalOpcode.InputX, FunctionalValueType.Scalar),
            new(FunctionalOpcode.InputY, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 3.25f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2.75f),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2.2f),
            new(FunctionalOpcode.CircleSdf, FunctionalValueType.Scalar, [0,1,2,3,4])];
        var expression = FunctionalExpression.CreateValidated(nodes, [], 5, FunctionalValueType.Scalar,
            new(0, 0, 7, 6), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
        var color = new SicColor(9, 19, 29, 201);
        var actual = new FunctionalRasterizer().RasterizeMask(7, 6, compiled,
            FunctionalApplication.Fill(color), FunctionalCoveragePolicy.FixedFourSamples, new());
        byte[] expected = new byte[7 * 6 * 4];
        (float X, float Y)[] offsets = [(.25f, .25f), (.75f, .25f), (.25f, .75f), (.75f, .75f)];
        for (int y = 0; y < 6; y++)
            for (int x = 0; x < 7; x++)
            {
                int covered = offsets.Count(offset => FunctionalEvaluator.Evaluate(compiled,
                    x + offset.X, y + offset.Y).Value <= 0);
                if (covered == 0) continue;
                int index = (y * 7 + x) * 4;
                expected[index] = color.Red;
                expected[index + 1] = color.Green;
                expected[index + 2] = color.Blue;
                expected[index + 3] = (byte)((color.Alpha * covered + 2) / 4);
            }
        Assert.Equal(expected, actual.Pixels.ToArray());
    }
}
