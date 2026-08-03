using SIC.Contracts.Models;
using SIC.Format;
using SIC.Rendering;
using SIC.Validation;

namespace SIC.Compiler.Pipeline;

/// <summary>
/// Exact Core verification boundary: serialize, reload, validate, render and
/// measure fidelity against the canonical RGBA8 raster.
/// </summary>
public sealed class SicExactCandidateEvaluator : ISicCandidateEvaluator
{
    public SicCandidateEvaluation Evaluate(
        SicCandidateProposal proposal,
        SicSynthesisContext context,
        TimeSpan synthesisElapsed)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(context);
        proposal.Validate();
        context.CancellationToken.ThrowIfCancellationRequested();

        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        byte[] bytes = new SicBinarySerializer().Serialize(proposal.Program);
        SicProgram materialized = new SicBinaryLoader().Load(bytes);
        ValidationResult validation = new SicProgramValidator().Validate(materialized);
        if (!validation.IsValid)
            return Rejected(proposal, bytes, synthesisElapsed, started,
                $"Candidate is not SIC Exact Core conforming: {string.Join("; ", validation.Errors)}");

        context.CancellationToken.ThrowIfCancellationRequested();
        SicImage rendered = new SicRenderer().Render(
            materialized.Header.CanvasWidth,
            materialized.Header.CanvasHeight,
            materialized.Instructions,
            materialized.SymbolTable,
            materialized.PatternTable);
        SicCandidateFidelity fidelity = Compare(context.Raster, rendered);
        string? rejection = fidelity.DimensionsMatch
            ? fidelity.Exact ? null : "Serialized candidate did not reproduce the canonical RGBA8 raster exactly."
            : $"Candidate canvas {rendered.Width}x{rendered.Height} does not match source canvas {context.Raster.Width}x{context.Raster.Height}.";
        return new(proposal, materialized, bytes, fidelity,
            synthesisElapsed + System.Diagnostics.Stopwatch.GetElapsedTime(started), rejection);
    }

    private static SicCandidateEvaluation Rejected(
        SicCandidateProposal proposal,
        byte[] bytes,
        TimeSpan synthesisElapsed,
        long started,
        string reason) =>
        new(proposal, null, bytes, null,
            synthesisElapsed + System.Diagnostics.Stopwatch.GetElapsedTime(started), reason);

    private static SicCandidateFidelity Compare(SicImage expected, SicImage actual)
    {
        if (expected.Width != actual.Width || expected.Height != actual.Height)
        {
            long expectedPixels = (long)expected.Width * expected.Height;
            return new(false, expectedPixels, 1, 255, 255);
        }

        ReadOnlySpan<byte> left = expected.Pixels;
        ReadOnlySpan<byte> right = actual.Pixels;
        long differentPixels = 0;
        long absoluteError = 0;
        byte maximumError = 0;
        for (int offset = 0; offset < left.Length; offset += 4)
        {
            bool different = false;
            for (int channel = 0; channel < 4; channel++)
            {
                byte error = (byte)Math.Abs(left[offset + channel] - right[offset + channel]);
                absoluteError += error;
                maximumError = Math.Max(maximumError, error);
                different |= error != 0;
            }
            if (different) differentPixels++;
        }

        long pixels = (long)expected.Width * expected.Height;
        return new(true, differentPixels, (double)differentPixels / pixels,
            (double)absoluteError / (pixels * 4), maximumError);
    }
}
