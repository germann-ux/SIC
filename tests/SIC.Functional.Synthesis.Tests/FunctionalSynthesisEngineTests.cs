using SIC.Contracts.Models;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Contracts.Results;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Synthesis.Analysis;
using SIC.Functional.Synthesis;
using SIC.Rendering;

namespace SIC.Functional.Synthesis.Tests;

public sealed class FunctionalSynthesisEngineTests
{
    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void CircleDatasetProducesRepeatableExactCandidate(int size)
    {
        var source = Circle(size, size / 2f, size / 2f, size / 4f);
        var engine = new FunctionalSynthesisEngine();
        var first = engine.Synthesize(source, FunctionalSynthesisProfile.ConservativeExact());
        var second = engine.Synthesize(source, FunctionalSynthesisProfile.ConservativeExact());
        var candidates = Assert.Single(first.Regions).ParetoFrontier;
        Assert.Contains(candidates, candidate => candidate.Family == "circle-sdf-v1" &&
            candidate.Metrics.EstimateScope == FunctionalArtifactScope.SingleRegionFullCanvas && candidate.Metrics.Error.DifferentPixels == 0);
        Assert.Equal(candidates.Select(ExpressionShape), Assert.Single(second.Regions).ParetoFrontier.Select(ExpressionShape));
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void LineAndQuadraticFamiliesReachExactOracleAtThreeResolutions(int size)
    {
        var color = new SicColor(50, 60, 70, 255);
        var halfPlane = new SicImage((uint)size, (uint)size);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            if ((x + .5f) + (y + .5f) - size <= 0) halfPlane.BlendPixel(x, y, color);
        var line = new FunctionalSynthesisEngine().Synthesize(halfPlane, FunctionalSynthesisProfile.ConservativeExact());
        Assert.Contains(Assert.Single(line.Regions).ParetoFrontier, candidate => candidate.Family == "line-implicit-v1" && candidate.Metrics.Error.DifferentPixels == 0);

        var ellipse = new SicImage((uint)size, (uint)size);
        float cx = size / 2f, cy = size / 2f, rx = size / 4f, ry = size / 8f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            if (MathF.Pow((x + .5f - cx) / rx, 2) + MathF.Pow((y + .5f - cy) / ry, 2) <= 1) ellipse.BlendPixel(x, y, color);
        var quadratic = new FunctionalSynthesisEngine().Synthesize(ellipse, FunctionalSynthesisProfile.ConservativeExact());
        Assert.Contains(Assert.Single(quadratic.Regions).ParetoFrontier, candidate => candidate.Family == "quadratic-implicit-v1" && candidate.Metrics.Error.DifferentPixels == 0);
    }

    [Fact]
    public void TransparentDatasetStopsBeforeFamilySearch()
    {
        var result = new FunctionalSynthesisEngine().Synthesize(new SicImage(8, 8), FunctionalSynthesisProfile.ConservativeExact());
        Assert.Empty(result.Regions);
        Assert.False(result.LimitsReached);
        Assert.Empty(result.Compositions);
    }

    [Fact]
    public void ContourOrderingIsRowMajorAndStable()
    {
        byte[] mask = [255,255, 255,255];
        var region = FunctionalRegion.Create("r", new(3, 4, 2, 2), mask);
        Assert.Equal(new[] { new FunctionalContourPoint(3,4), new(4,4), new(3,5), new(4,5) }, FunctionalContourExtractor.Extract(region));
    }

    private static SicImage Circle(int size, float cx, float cy, float radius)
    {
        var image = new SicImage((uint)size, (uint)size);
        var color = new SicColor(40, 80, 120, 255);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            if (MathF.Sqrt(MathF.Pow(x + .5f - cx, 2) + MathF.Pow(y + .5f - cy, 2)) - radius <= 0) image.BlendPixel(x, y, color);
        return image;
    }

    private static string ExpressionShape(FunctionalCandidate candidate) =>
        string.Join('|', candidate.QuantizedExpression.Nodes.Select(node =>
            $"{node.Opcode}:{node.OutputType}:{node.Immediate:R}:{string.Join('.', node.Inputs)}"));
}
