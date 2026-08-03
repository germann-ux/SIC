using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Rendering;
using SIC.Compiler.Pipeline;

namespace SIC.Compiler;

public sealed class SicRasterCompiler
{
    private static readonly SicColor Transparent = new(0, 0, 0, 0);
    private readonly IReadOnlyList<ISicCandidateSource> _sources;
    private readonly ISicCandidateEvaluator _evaluator;
    private readonly ISicCandidateSelectionPolicy _selectionPolicy;
    private readonly SicCompilationLimits _limits;

    public SicRasterCompiler() : this(
        [new MergedRectanglesPass(), new LinearGradientPass(), new TiledPatternPass()]) { }

    public SicRasterCompiler(IEnumerable<ISicSynthesisPass> passes)
        : this(
            ValidatePasses(passes).Select(pass => new SicLegacySynthesisPassAdapter(pass)),
            new SicExactCandidateEvaluator(),
            new SicSmallestExactCandidatePolicy(),
            new SicCompilationLimits()) { }

    public SicRasterCompiler(
        IEnumerable<ISicCandidateSource> sources,
        ISicCandidateEvaluator? evaluator = null,
        ISicCandidateSelectionPolicy? selectionPolicy = null,
        SicCompilationLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sources = sources.ToArray();
        if (_sources.Count == 0) throw new ArgumentException("At least one candidate source is required.", nameof(sources));
        if (_sources.Any(source => source is null)) throw new ArgumentException("Candidate sources cannot contain null.", nameof(sources));
        if (_sources.Any(source => string.IsNullOrWhiteSpace(source.Name)))
            throw new ArgumentException("Candidate source names cannot be empty.", nameof(sources));
        if (_sources.Select(source => source.Name).Distinct(StringComparer.Ordinal).Count() != _sources.Count)
            throw new ArgumentException("Candidate source names must be unique.", nameof(sources));
        _evaluator = evaluator ?? new SicExactCandidateEvaluator();
        _selectionPolicy = selectionPolicy ?? new SicSmallestExactCandidatePolicy();
        _limits = (limits ?? new SicCompilationLimits()).Validate();
    }

    public SicCompilationResult Compile(
        SicImage image,
        int? sourceByteLength = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);
        SicSynthesisContext context = new(image, _limits, cancellationToken);
        List<SicCandidateEvaluation> evaluations = [];
        List<SicCompilationCandidate> reports = [];
        HashSet<string> strategies = new(StringComparer.Ordinal);

        foreach (ISicCandidateSource source in _sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            SicCandidateSourceResult synthesis = source.CreateCandidates(context)
                ?? throw new InvalidOperationException($"Candidate source '{source.Name}' returned null.");
            TimeSpan elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(started);
            if (synthesis.Candidates is null)
                throw new InvalidOperationException($"Candidate source '{source.Name}' returned a null candidate collection.");
            if (synthesis.Candidates.Count == 0)
            {
                reports.Add(new(source.Name, 0, 0, 0, false, 0, false,
                    null, elapsed, synthesis.NotApplicableReason ?? "Source did not produce a candidate."));
                continue;
            }
            foreach (SicCandidateProposal proposal in synthesis.Candidates)
            {
                if (proposal is null)
                    throw new InvalidOperationException($"Candidate source '{source.Name}' returned a null proposal.");
                if (evaluations.Count >= _limits.MaximumCandidateCount)
                    throw new InvalidOperationException($"Candidate count exceeds the configured limit of {_limits.MaximumCandidateCount}.");
                proposal.Validate();
                if (!strategies.Add(proposal.Strategy))
                    throw new InvalidOperationException($"Candidate strategy '{proposal.Strategy}' is not unique.");
                SicCandidateEvaluation evaluation = _evaluator.Evaluate(proposal, context, elapsed);
                evaluations.Add(evaluation);
                reports.Add(ToReport(evaluation));
            }
        }

        SicCandidateEvaluation best = _selectionPolicy.Select(evaluations)
            ?? throw new InvalidOperationException("No exact SIC candidate could be generated within the active profile.");
        if (!best.Exact || !evaluations.Contains(best))
            throw new InvalidOperationException("The Exact Core selection policy must return an evaluated exact candidate.");
        byte[] bestBytes = best.SerializedBytes!;
        SicProgram bestProgram = best.MaterializedProgram!;
        if (sourceByteLength is int sourceBytes && bestBytes.Length >= sourceBytes)
            return new(false, null, null,
                $"Best exact SIC candidate '{best.Proposal.Strategy}' ({bestBytes.Length} bytes) is not smaller than source raster ({sourceBytes} bytes).",
                bestProgram.Instructions.Count, best.Proposal.Strategy, reports);
        return new(true, bestProgram, bestBytes,
            $"Selected exact candidate '{best.Proposal.Strategy}' ({bestBytes.Length} bytes).",
            bestProgram.Instructions.Count, best.Proposal.Strategy, reports);
    }

    private static IReadOnlyList<ISicSynthesisPass> ValidatePasses(IEnumerable<ISicSynthesisPass> passes)
    {
        ArgumentNullException.ThrowIfNull(passes);
        ISicSynthesisPass[] materialized = passes.ToArray();
        if (materialized.Length == 0) throw new ArgumentException("At least one synthesis pass is required.", nameof(passes));
        if (materialized.Any(pass => pass is null)) throw new ArgumentException("Synthesis passes cannot contain null.", nameof(passes));
        if (materialized.Any(pass => string.IsNullOrWhiteSpace(pass.Strategy)))
            throw new ArgumentException("Synthesis pass strategy names cannot be empty.", nameof(passes));
        if (materialized.Select(pass => pass.Strategy).Distinct(StringComparer.Ordinal).Count() != materialized.Length)
            throw new ArgumentException("Synthesis pass strategy names must be unique.", nameof(passes));
        return materialized;
    }

    private static SicCompilationCandidate ToReport(SicCandidateEvaluation evaluation) => new(
        evaluation.Proposal.Strategy,
        evaluation.SerializedBytes?.Length ?? 0,
        evaluation.Proposal.Program.Instructions.Count,
        evaluation.Proposal.Program.SymbolTable.Count,
        evaluation.Exact,
        evaluation.Proposal.Program.PatternTable.Count,
        true,
        evaluation.Proposal.EstimatedBytes,
        evaluation.Elapsed,
        evaluation.RejectionReason,
        evaluation.Fidelity,
        evaluation.Proposal.Description);

    private static SicProgram BuildRectangleProgram(SicImage image)
    {
        SicColor background = ChooseBackground(image);
        List<SicInstruction> instructions = [new(SicOpcode.Clear, new ClearPayload(background))];
        instructions.AddRange(BuildMergedRectangles(image.Pixels, (int)image.Width, (int)image.Height, background)
            .Select(payload => new SicInstruction(SicOpcode.FillRect, payload)));
        instructions.Add(new(SicOpcode.End, EndPayload.Instance));
        EnsureInstructionLimit(instructions.Count);
        return new(Header(image.Width, image.Height, hasPatterns: false), instructions);
    }

    private static SicColor ChooseBackground(SicImage image)
    {
        ReadOnlySpan<byte> pixels = image.Pixels;
        bool allOpaque = true;
        Dictionary<SicColor, int> frequencies = new();
        for (int offset = 0; offset < pixels.Length; offset += 4)
        {
            SicColor color = new(pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]);
            allOpaque &= color.Alpha == 255;
            frequencies[color] = frequencies.GetValueOrDefault(color) + 1;
        }
        return allOpaque ? frequencies.MaxBy(pair => pair.Value).Key : Transparent;
    }

    private static List<FillRectPayload> BuildMergedRectangles(
        ReadOnlySpan<byte> pixels, int width, int height, SicColor? skippedColor)
    {
        Dictionary<RunKey, ActiveRectangle> active = new();
        List<FillRectPayload> completed = [];
        for (int y = 0; y < height; y++)
        {
            HashSet<RunKey> rowRuns = [];
            int x = 0;
            while (x < width)
            {
                SicColor color = ReadColor(pixels, width, x, y);
                int end = x + 1;
                while (end < width && ReadColor(pixels, width, end, y) == color) end++;
                if (skippedColor is null || color != skippedColor.Value)
                {
                    RunKey key = new(x, end - x, color);
                    rowRuns.Add(key);
                    if (active.TryGetValue(key, out ActiveRectangle? rectangle)) rectangle.Height++;
                    else active[key] = new ActiveRectangle(y);
                }
                x = end;
            }
            foreach (RunKey stale in active.Keys.Where(key => !rowRuns.Contains(key)).ToArray())
            {
                Complete(stale, active[stale], completed);
                active.Remove(stale);
            }
        }
        foreach ((RunKey key, ActiveRectangle rectangle) in active) Complete(key, rectangle, completed);
        return completed;
    }

    private static void Complete(RunKey key, ActiveRectangle rectangle, List<FillRectPayload> output) =>
        output.Add(new(key.X, rectangle.StartY, key.Width, rectangle.Height, key.Color));

    private static SicProgram? BuildGradientProgram(SicImage image)
    {
        if (image.Width < 2 || image.Height < 1) return null;
        SicColor left = ReadColor(image.Pixels, (int)image.Width, 0, 0);
        SicColor right = ReadColor(image.Pixels, (int)image.Width, (int)image.Width - 1, 0);
        bool rowsEqual = true;
        for (int y = 1; y < image.Height && rowsEqual; y++)
            rowsEqual = image.Pixels[..checked((int)image.Width * 4)]
                .SequenceEqual(image.Pixels.Slice(checked(y * (int)image.Width * 4), checked((int)image.Width * 4)));
        if (rowsEqual)
        {
            List<SicInstruction> horizontal =
            [
                new(SicOpcode.Clear, new ClearPayload(Transparent)),
                new(SicOpcode.FillLinearGradient, new FillLinearGradientPayload(
                    0, 0, image.Width, image.Height, 0.5f, 0.5f, image.Width - 0.5f, 0.5f, left, right)),
                new(SicOpcode.End, EndPayload.Instance)
            ];
            return new(Header(image.Width, image.Height, false), horizontal);
        }

        SicColor top = ReadColor(image.Pixels, (int)image.Width, 0, 0);
        SicColor bottom = ReadColor(image.Pixels, (int)image.Width, 0, (int)image.Height - 1);
        bool columnsEqual = true;
        for (int y = 0; y < image.Height && columnsEqual; y++)
            for (int x = 1; x < image.Width && columnsEqual; x++)
                columnsEqual = ReadColor(image.Pixels, (int)image.Width, x, y) == ReadColor(image.Pixels, (int)image.Width, 0, y);
        if (!columnsEqual) return null;
        List<SicInstruction> vertical =
        [
            new(SicOpcode.Clear, new ClearPayload(Transparent)),
            new(SicOpcode.FillLinearGradient, new FillLinearGradientPayload(
                0, 0, image.Width, image.Height, 0.5f, 0.5f, 0.5f, image.Height - 0.5f, top, bottom)),
            new(SicOpcode.End, EndPayload.Instance)
        ];
        return new(Header(image.Width, image.Height, false), vertical);
    }

    private static SicProgram? BuildPatternProgram(SicImage image)
    {
        (int tileWidth, int tileHeight) = FindPeriod(image);
        int instances = ((int)image.Width / tileWidth) * ((int)image.Height / tileHeight);
        if (instances < 4) return null;
        byte[] tile = new byte[tileWidth * tileHeight * 4];
        for (int y = 0; y < tileHeight; y++)
            image.Pixels.Slice(y * (int)image.Width * 4, tileWidth * 4).CopyTo(tile.AsSpan(y * tileWidth * 4));
        List<SicInstruction> symbolInstructions = BuildMergedRectangles(tile, tileWidth, tileHeight, skippedColor: null)
            .Select(payload => new SicInstruction(SicOpcode.FillRect, payload)).ToList();
        if ((long)instances * (symbolInstructions.Count + 1L) + 3 > SicConstants.MaximumExecutedInstructions) return null;
        SicPattern pattern = new(1, tileWidth, tileHeight, symbolInstructions);
        List<SicInstruction> main =
        [
            new(SicOpcode.Clear, new ClearPayload(Transparent)),
            new(SicOpcode.DrawPattern, new DrawPatternPayload(1, 0, 0, image.Width, image.Height)),
            new(SicOpcode.End, EndPayload.Instance)
        ];
        EnsureInstructionLimit(main.Count);
        return new(Header(image.Width, image.Height, true), main,
            Patterns: new Dictionary<ushort, SicPattern> { [1] = pattern });
    }

    private static (int Width, int Height) FindPeriod(SicImage image)
    {
        int width = (int)image.Width, height = (int)image.Height;
        int periodX = width;
        for (int candidate = 1; candidate <= width; candidate++)
            if (width % candidate == 0 && Repeats(image.Pixels, width, height, candidate, height))
            {
                periodX = candidate;
                break;
            }
        int periodY = height;
        for (int candidate = 1; candidate <= height; candidate++)
            if (height % candidate == 0 && Repeats(image.Pixels, width, height, periodX, candidate))
            {
                periodY = candidate;
                break;
            }
        return (periodX, periodY);
    }

    private static bool Repeats(ReadOnlySpan<byte> pixels, int width, int height, int periodX, int periodY)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (ReadColor(pixels, width, x, y) != ReadColor(pixels, width, x % periodX, y % periodY)) return false;
        return true;
    }

    private static SicHeader Header(uint width, uint height, bool hasPatterns) => new(
        SicConstants.Magic, 0, 1, 1, 24, width, height,
        SicConstants.GlobalFlagUsesAlpha | (hasPatterns ? SicConstants.GlobalFlagHasPatterns : 0), 0);

    private static void EnsureInstructionLimit(int count)
    {
        if (count > SicConstants.MaximumInstructionsPerStream)
            throw new InvalidOperationException("PNG requires more instructions than the minimal profile permits.");
    }

    private static SicColor ReadColor(ReadOnlySpan<byte> pixels, int width, int x, int y)
    {
        int offset = ((y * width) + x) * 4;
        return new(pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]);
    }

    private readonly record struct RunKey(int X, int Width, SicColor Color);
    private sealed class ActiveRectangle(int startY) { public int StartY { get; } = startY; public int Height { get; set; } = 1; }
    private sealed class MergedRectanglesPass : ISicSynthesisPass
    {
        public string Strategy => "merged-rectangles";
        public SicSynthesisPassResult Synthesize(SicImage raster) =>
            SicSynthesisPassResult.Candidate(BuildRectangleProgram(raster));
    }

    private sealed class LinearGradientPass : ISicSynthesisPass
    {
        public string Strategy => "linear-gradient";
        public SicSynthesisPassResult Synthesize(SicImage raster) =>
            BuildGradientProgram(raster) is { } program
                ? SicSynthesisPassResult.Candidate(program)
                : SicSynthesisPassResult.NotApplicable("Raster is not an exact horizontal or vertical linear gradient.");
    }

    private sealed class TiledPatternPass : ISicSynthesisPass
    {
        public string Strategy => "tiled-pattern";
        public SicSynthesisPassResult Synthesize(SicImage raster) =>
            BuildPatternProgram(raster) is { } program
                ? SicSynthesisPassResult.Candidate(program)
                : SicSynthesisPassResult.NotApplicable("Raster has no reusable exact tile within the execution budget.");
    }
}
