using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Format;
using SIC.Rendering;
using SIC.Validation;

namespace SIC.Compiler;

public sealed class SicRasterCompiler
{
    private static readonly SicColor Transparent = new(0, 0, 0, 0);
    private readonly IReadOnlyList<ISicSynthesisPass> _passes;

    public SicRasterCompiler() : this(
        [new MergedRectanglesPass(), new LinearGradientPass(), new TiledPatternPass()]) { }

    public SicRasterCompiler(IEnumerable<ISicSynthesisPass> passes)
    {
        ArgumentNullException.ThrowIfNull(passes);
        _passes = passes.ToArray();
        if (_passes.Count == 0) throw new ArgumentException("At least one synthesis pass is required.", nameof(passes));
        if (_passes.Any(pass => pass is null)) throw new ArgumentException("Synthesis passes cannot contain null.", nameof(passes));
        if (_passes.Select(pass => pass.Strategy).Distinct(StringComparer.Ordinal).Count() != _passes.Count)
            throw new ArgumentException("Synthesis pass strategy names must be unique.", nameof(passes));
    }

    public SicCompilationResult Compile(SicImage image, int? sourceByteLength = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        List<MaterializedCandidate> exactCandidates = [];
        List<SicCompilationCandidate> reports = [];

        foreach (ISicSynthesisPass pass in _passes)
        {
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            SicSynthesisPassResult synthesis = pass.Synthesize(image);
            TimeSpan elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(started);
            if (!synthesis.Applicable || synthesis.Program is null)
            {
                reports.Add(new(pass.Strategy, 0, 0, 0, false, 0, false,
                    synthesis.EstimatedBytes, elapsed, synthesis.Reason ?? "Pass did not produce a candidate."));
                continue;
            }
            Evaluate(pass.Strategy, synthesis.Program, image, exactCandidates, reports,
                synthesis.EstimatedBytes, elapsed);
        }

        MaterializedCandidate best = exactCandidates.MinBy(candidate => candidate.Bytes.Length)
            ?? throw new InvalidOperationException("No exact SIC candidate could be generated within the active profile.");
        if (sourceByteLength is int sourceBytes && best.Bytes.Length >= sourceBytes)
            return new(false, null, null,
                $"Best exact SIC candidate '{best.Strategy}' ({best.Bytes.Length} bytes) is not smaller than source raster ({sourceBytes} bytes).",
                best.Program.Instructions.Count, best.Strategy, reports);
        return new(true, best.Program, best.Bytes,
            $"Selected smallest exact candidate '{best.Strategy}' ({best.Bytes.Length} bytes).",
            best.Program.Instructions.Count, best.Strategy, reports);
    }

    private static void Evaluate(string strategy, SicProgram program, SicImage source,
        List<MaterializedCandidate> exactCandidates, List<SicCompilationCandidate> reports,
        int? estimatedBytes, TimeSpan synthesisElapsed)
    {
        long verificationStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        byte[] bytes = new SicBinarySerializer().Serialize(program);
        SicProgram emittedProgram = new SicBinaryLoader().Load(bytes);
        ValidationResult validation = new SicProgramValidator().Validate(emittedProgram);
        if (!validation.IsValid)
        {
            TimeSpan invalidElapsed = synthesisElapsed + System.Diagnostics.Stopwatch.GetElapsedTime(verificationStarted);
            reports.Add(new(strategy, bytes.Length, program.Instructions.Count, program.SymbolTable.Count, false,
                program.PatternTable.Count, true, estimatedBytes, invalidElapsed,
                $"Candidate is not SIC Exact Core conforming: {string.Join("; ", validation.Errors)}"));
            return;
        }
        SicImage rendered = new SicRenderer().Render(
            emittedProgram.Header.CanvasWidth, emittedProgram.Header.CanvasHeight,
            emittedProgram.Instructions, emittedProgram.SymbolTable, emittedProgram.PatternTable);
        bool dimensionsMatch = source.Width == rendered.Width && source.Height == rendered.Height;
        bool exact = dimensionsMatch && source.Pixels.SequenceEqual(rendered.Pixels);
        TimeSpan elapsed = synthesisElapsed + System.Diagnostics.Stopwatch.GetElapsedTime(verificationStarted);
        reports.Add(new(strategy, bytes.Length, program.Instructions.Count, program.SymbolTable.Count, exact,
            program.PatternTable.Count, true, estimatedBytes, elapsed,
            exact ? null : dimensionsMatch
                ? "Serialized candidate did not reproduce the canonical RGBA8 raster exactly."
                : $"Candidate canvas {rendered.Width}x{rendered.Height} does not match source canvas {source.Width}x{source.Height}."));
        if (exact) exactCandidates.Add(new(strategy, emittedProgram, bytes));
    }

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
    private sealed record MaterializedCandidate(string Strategy, SicProgram Program, byte[] Bytes);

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
