using SIC.Compiler;
using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Rendering;
using SIC.Selection;

namespace SIC.Integration.Tests;

public class ConsolidationTests
{
    [Fact]
    public void RasterCompiler_CompilesCanonicalRasterWithoutPngFrontend()
    {
        SicImage raster = new SicRenderer().Render(1, 1,
        [
            new(SicOpcode.Clear, new ClearPayload(new(7, 8, 9, 255))),
            new(SicOpcode.End, EndPayload.Instance)
        ]);

        SicCompilationResult result = new SicRasterCompiler().Compile(raster);

        Assert.True(result.Accepted);
        Assert.Equal("merged-rectangles", result.Strategy);
        Assert.All(result.Candidates, candidate => Assert.NotNull(candidate.Elapsed));
        Assert.Contains(result.Candidates, candidate =>
            candidate.Strategy == "linear-gradient" && !candidate.Applicable && candidate.DiscardReason is not null);
    }

    [Fact]
    public void RasterCompiler_UsesExtensiblePassContractAndReportsVerificationFailure()
    {
        SicImage raster = new SicRenderer().Render(2, 3,
        [
            new(SicOpcode.Clear, new ClearPayload(new(1, 2, 3, 255))),
            new(SicOpcode.End, EndPayload.Instance)
        ]);
        ISicSynthesisPass invalid = new FixedPass("invalid", new SicProgram(
            new(SicConstants.Magic, 0, 1, 1, 24, 2, 3, SicConstants.GlobalFlagUsesAlpha, 0),
            [new(SicOpcode.Clear, new ClearPayload(new(1, 2, 3, 255)))]));
        ISicSynthesisPass wrongDimensions = new FixedPass("wrong-dimensions", new SicProgram(
            new(SicConstants.Magic, 0, 1, 1, 24, 3, 2, SicConstants.GlobalFlagUsesAlpha, 0),
            [new(SicOpcode.Clear, new ClearPayload(new(1, 2, 3, 255))), new(SicOpcode.End, EndPayload.Instance)]));
        ISicSynthesisPass good = new FixedPass("good", new SicProgram(
            new(SicConstants.Magic, 0, 1, 1, 24, 2, 3, SicConstants.GlobalFlagUsesAlpha, 0),
            [new(SicOpcode.Clear, new ClearPayload(new(1, 2, 3, 255))), new(SicOpcode.End, EndPayload.Instance)]));

        SicCompilationResult result = new SicRasterCompiler([invalid, wrongDimensions, good]).Compile(raster);

        Assert.Equal("good", result.Strategy);
        Assert.Contains(result.Candidates, candidate =>
            candidate.Strategy == "invalid" && !candidate.Exact && candidate.DiscardReason!.Contains("not SIC Exact Core conforming"));
        Assert.Contains(result.Candidates, candidate =>
            candidate.Strategy == "wrong-dimensions" && !candidate.Exact && candidate.DiscardReason!.Contains("does not match source canvas"));
    }

    [Fact]
    public void Selector_SeparatesCheapPreselectionFromMeasuredArbitration()
    {
        SicImage noisy = new SicRenderer().Render(16, 16,
            Enumerable.Range(0, 256).Select(index => new SicInstruction(SicOpcode.FillRect,
                new FillRectPayload(index % 16, index / 16, 1, 1,
                    new((byte)index, (byte)(index * 17), (byte)(index * 31), 255))))
            .Append(new(SicOpcode.End, EndPayload.Instance)).ToArray());

        SicRasterAnalysis analysis = new SicRasterPreselector().Analyze(noisy);
        SicFormatChoice choice = new SicFormatArbiter().Decide(100, 80, 90);

        Assert.False(analysis.ShouldAttemptSic);
        Assert.Equal(SicFormatChoice.WebP, choice);
    }

    private sealed class FixedPass(string strategy, SicProgram program) : ISicSynthesisPass
    {
        public string Strategy => strategy;
        public SicSynthesisPassResult Synthesize(SicImage raster) => SicSynthesisPassResult.Candidate(program, 42);
    }
}
