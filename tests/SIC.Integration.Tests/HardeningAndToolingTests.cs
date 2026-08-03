using System.Buffers.Binary;
using System.IO.Compression;
using SIC.Compiler;
using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Format;
using SIC.Rendering;
using SIC.Runtime;
using SIC.Selection;
using SIC.Validation;

namespace SIC.Integration.Tests;

public class HardeningAndToolingTests
{
    [Fact]
    public void Golden_MinimalSerializationMatchesCanonicalBytes()
    {
        SicProgram program = new(new("SIC0", 0, 1, 1, 24, 1, 1, SicConstants.GlobalFlagUsesAlpha, 0),
        [
            new(SicOpcode.Clear, new ClearPayload(new(255, 0, 0, 255))),
            new(SicOpcode.End, EndPayload.Instance)
        ]);
        byte[] actual = new SicBinarySerializer().Serialize(program, includeCrc: false);
        byte[] expected = Convert.FromHexString(
            "5349433000010118" + "01000000010000000100000000000000" +
            "434F44450C0000000100000000000000" + "01000400FF0000FF00000000");
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Serializer_RoundTripsPaletteSymbolsAndCrc()
    {
        SicColor red = new(255, 0, 0, 255);
        SicSymbol symbol = new(4, 0, 0, 1, 1, [new(SicOpcode.FillRect, new FillRectPayload(0, 0, 1, 1, red))]);
        SicHeader header = new("SIC0", 0, 1, 1, 24, 2, 2,
            SicConstants.GlobalFlagUsesAlpha | SicConstants.GlobalFlagUsesPalette | SicConstants.GlobalFlagHasSymbols, 0);
        SicProgram input = new(header,
            [new(SicOpcode.DrawSymbol, new DrawSymbolPayload(4)), new(SicOpcode.End, EndPayload.Instance)],
            Symbols: new Dictionary<ushort, SicSymbol> { [4] = symbol }, Palette: [red]);

        byte[] bytes = new SicBinarySerializer().Serialize(input);
        SicProgram output = new SicBinaryLoader().Load(bytes);
        SicImage image = new SicExecutionPipeline().LoadValidateExecuteRender(bytes);

        Assert.Single(output.ColorPalette);
        Assert.Single(output.SymbolTable);
        Assert.Equal(red, output.ColorPalette[0]);
        Assert.Equal((byte)255, image.Pixels[0]);
    }

    [Fact]
    public void Loader_RejectsCrcMismatchAndBytesAfterEnd()
    {
        SicProgram program = new(new("SIC0", 0, 1, 1, 24, 1, 1, 0, 0), [new(SicOpcode.End, EndPayload.Instance)]);
        byte[] crcBytes = new SicBinarySerializer().Serialize(program);
        crcBytes[^1] ^= 0xFF;
        Assert.Throws<SicFormatException>(() => new SicBinaryLoader().Load(crcBytes));

        byte[] noCrc = new SicBinarySerializer().Serialize(program, includeCrc: false);
        Array.Resize(ref noCrc, noCrc.Length + 4);
        BinaryPrimitives.WriteUInt32LittleEndian(noCrc.AsSpan(28, 4), 8);
        Assert.Throws<SicFormatException>(() => new SicBinaryLoader().Load(noCrc));
    }

    [Fact]
    public void Loader_AcceptsReadableNonSeekableStreams()
    {
        SicProgram program = new(new("SIC0", 0, 1, 1, 24, 1, 1, 0, 0), [new(SicOpcode.End, EndPayload.Instance)]);
        using NonSeekableReadStream stream = new(new SicBinarySerializer().Serialize(program));

        SicProgram loaded = new SicBinaryLoader().Load(stream);

        Assert.Single(loaded.Instructions);
    }

    [Fact]
    public void Security_RejectsCanvasOutsideOperationalLimits()
    {
        SicProgram program = new(new("SIC0", 0, 1, 1, 24, 20_000, 20_000, 0, 0),
            [new(SicOpcode.End, EndPayload.Instance)]);
        var result = new SIC.Validation.SicProgramValidator().Validate(program);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("operational limits"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SicImage(20_000, 20_000));
    }

    [Fact]
    public void Validator_RejectsUnbalancedStateAndDeepSymbolChainsIteratively()
    {
        Dictionary<ushort, SicSymbol> symbols = new();
        for (ushort id = 0; id < 100; id++)
        {
            IReadOnlyList<SicInstruction> instructions = id == 99
                ? Array.Empty<SicInstruction>()
                : [new(SicOpcode.DrawSymbol, new DrawSymbolPayload((ushort)(id + 1)))];
            symbols[id] = new(id, 0, 0, 1, 1, instructions);
        }
        SicProgram program = new(
            new("SIC0", 0, 1, 1, 24, 1, 1, SicConstants.GlobalFlagHasSymbols, 0),
            [new(SicOpcode.PushState, PushStatePayload.Instance), new(SicOpcode.End, EndPayload.Instance)],
            Symbols: symbols);

        var result = new SIC.Validation.SicProgramValidator().Validate(program);

        Assert.Contains(result.Errors, error => error.Contains("unmatched PUSH_STATE"));
        Assert.Contains(result.Errors, error => error.Contains("depth limit"));
    }

    [Fact]
    public void Compiler_DecodesPngCompilesExactPixelsAndSelectorExplainsChoice()
    {
        byte[] png = Png(4, 2, Enumerable.Repeat(new SicColor(12, 34, 56, 255), 8).ToArray());
        SicCompilationResult compilation = new SicPngCompiler().Compile(png, requireSmallerThanSource: false);

        Assert.True(compilation.Accepted);
        SicImage rendered = new SicExecutionPipeline().LoadValidateExecuteRender(compilation.SerializedBytes!);
        Assert.Equal((byte)12, rendered.Pixels[0]);
        SicFormatDecision decision = new SicFormatSelector().Select(rendered);
        Assert.Equal(SicFormatChoice.Sic, decision.Choice);
        Assert.True(decision.StructuralScore >= 0.72);
    }

    [Fact]
    public void Compiler_MergesUniformRowsAndMeasuredSelectorUsesActualSize()
    {
        byte[] png = Png(32, 32, Enumerable.Repeat(new SicColor(10, 20, 30, 255), 32 * 32).ToArray());

        SicCompilationResult compilation = new SicPngCompiler().Compile(png, requireSmallerThanSource: false);
        SicFormatDecision decision = new SicFormatSelector().Select(png);

        Assert.Equal("merged-rectangles", compilation.Strategy);
        Assert.Equal(2, compilation.InstructionCount);
        Assert.True(compilation.SerializedBytes!.Length < png.Length);
        Assert.Equal(SicFormatChoice.Sic, decision.Choice);
        Assert.Equal(compilation.SerializedBytes.Length, decision.SicBytes);
    }

    [Fact]
    public void Compiler_SelectsExactLinearGradientCandidate()
    {
        SicColor black = new(0, 0, 0, 255); SicColor white = new(255, 255, 255, 255);
        SicImage gradient = new SicRenderer().Render(32, 8,
        [
            new(SicOpcode.FillLinearGradient, new FillLinearGradientPayload(0, 0, 32, 8, 0.5f, 0.5f, 31.5f, 0.5f, black, white)),
            new(SicOpcode.End, EndPayload.Instance)
        ]);
        SicColor[] colors = Enumerable.Range(0, 32 * 8).Select(index =>
        {
            int offset = index * 4; return new SicColor(gradient.Pixels[offset], gradient.Pixels[offset + 1], gradient.Pixels[offset + 2], gradient.Pixels[offset + 3]);
        }).ToArray();

        SicCompilationResult compilation = new SicPngCompiler().Compile(Png(32, 8, colors), requireSmallerThanSource: false);

        Assert.Equal("linear-gradient", compilation.Strategy);
        Assert.Equal(3, compilation.InstructionCount);
        Assert.Contains(compilation.Candidates, candidate => candidate.Strategy == "linear-gradient" && candidate.Exact);
    }

    [Fact]
    public void Selector_DoesNotSkipExactHorizontalGradientBelowScoreThreshold()
    {
        SicColor black = new(0, 0, 0, 255); SicColor white = new(255, 255, 255, 255);
        SicImage gradient = new SicRenderer().Render(256, 64,
        [
            new(SicOpcode.FillLinearGradient, new FillLinearGradientPayload(0, 0, 256, 64, 0.5f, 0.5f, 255.5f, 0.5f, black, white)),
            new(SicOpcode.End, EndPayload.Instance)
        ]);
        SicColor[] colors = Enumerable.Range(0, 256 * 64).Select(index =>
        {
            int offset = index * 4;
            return new SicColor(gradient.Pixels[offset], gradient.Pixels[offset + 1], gradient.Pixels[offset + 2], gradient.Pixels[offset + 3]);
        }).ToArray();
        byte[] png = Png(256, 64, colors);

        SicFormatDecision decision = new SicFormatSelector().Select(png);

        Assert.True(decision.StructuralScore < 0.35);
        Assert.Equal(SicFormatChoice.Sic, decision.Choice);
        Assert.Equal("linear-gradient", decision.SicStrategy);
        Assert.True(decision.SicBytes!.Value < decision.PngBytes!.Value);
    }

    [Fact]
    public void Compiler_CanRepresentPeriodicTilesWithASymbol()
    {
        SicColor[] colors = new SicColor[16 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                colors[(y * 16) + x] = ((x / 2) + (y / 2)) % 2 == 0 ? new(240, 240, 240, 255) : new(20, 20, 20, 255);

        SicCompilationResult compilation = new SicPngCompiler().Compile(Png(16, 16, colors), requireSmallerThanSource: false);

        Assert.Equal("tiled-pattern", compilation.Strategy);
        Assert.Equal(3, compilation.InstructionCount);
        Assert.Empty(compilation.Program!.SymbolTable);
        Assert.Single(compilation.Program.PatternTable);
        Assert.Contains(compilation.Candidates, candidate => candidate.Strategy == "tiled-pattern" && candidate.Exact);
        Assert.Contains(compilation.Candidates, candidate => candidate.Strategy == "tiled-pattern" && candidate.PatternCount == 1 && candidate.SymbolCount == 0);
        SicProgram loaded = new SicBinaryLoader().Load(compilation.SerializedBytes!);
        Assert.True((loaded.Header.GlobalFlags & SicConstants.GlobalFlagHasPatterns) != 0);
        Assert.IsType<DrawPatternPayload>(loaded.Instructions[1].Payload);
        Assert.Equal(colors.SelectMany(c => new[] { c.Red, c.Green, c.Blue, c.Alpha }),
            new SicRenderer().Render(16, 16, loaded.Instructions, loaded.SymbolTable, loaded.PatternTable).Pixels.ToArray());
    }

    [Fact]
    public void Renderer_ClipsPartialPatternTilesToRequestedRegion()
    {
        SicColor red = new(255, 0, 0, 255);
        SicPattern tile = new(1, 2, 2,
            [new(SicOpcode.FillRect, new FillRectPayload(0, 0, 2, 2, red))]);
        SicImage image = new SicRenderer().Render(5, 3,
        [
            new(SicOpcode.DrawPattern, new DrawPatternPayload(1, 1, 1, 3, 1)),
            new(SicOpcode.End, EndPayload.Instance)
        ], new Dictionary<ushort, SicSymbol>(), new Dictionary<ushort, SicPattern> { [1] = tile });

        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 5; x++)
                Assert.Equal(x is >= 1 and < 4 && y == 1 ? red.Alpha : (byte)0,
                    image.Pixels[((y * 5) + x) * 4 + 3]);
    }

    [Fact]
    public void Renderer_RejectsPathologicalPatternExpansionBeforeIterating()
    {
        SicPattern tinyTile = new(1, float.Epsilon, float.Epsilon, []);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => new SicRenderer().Render(1, 1,
        [
            new(SicOpcode.DrawPattern, new DrawPatternPayload(1, 0, 0, 1, 1)),
            new(SicOpcode.End, EndPayload.Instance)
        ], new Dictionary<ushort, SicSymbol>(), new Dictionary<ushort, SicPattern> { [1] = tinyTile }));

        Assert.Contains("operational limits", error.Message);
    }

    [Fact]
    public void Renderer_ComposesPatternPlacementBeforeActiveScale()
    {
        SicColor red = new(255, 0, 0, 255);
        SicPattern tile = new(1, 1, 1, [new(SicOpcode.FillRect, new FillRectPayload(0, 0, 1, 1, red))]);
        SicImage image = new SicRenderer().Render(6, 2,
        [
            new(SicOpcode.Scale, new ScalePayload(2, 2)),
            new(SicOpcode.DrawPattern, new DrawPatternPayload(1, 1, 0, 1, 1)),
            new(SicOpcode.End, EndPayload.Instance)
        ], new Dictionary<ushort, SicSymbol>(), new Dictionary<ushort, SicPattern> { [1] = tile });

        Assert.Equal((byte)0, image.Pixels[3]);
        Assert.Equal((byte)255, image.Pixels[(2 * 4) + 3]);
        Assert.Equal((byte)255, image.Pixels[(3 * 4) + 3]);
    }

    [Fact]
    public void Validator_RejectsClearInsidePattern()
    {
        SicPattern pattern = new(1, 1, 1, [new(SicOpcode.Clear, new ClearPayload(new(1, 2, 3, 255)))]);
        SicProgram program = new(
            new(SicConstants.Magic, 0, 1, 1, 24, 1, 1, SicConstants.GlobalFlagUsesAlpha | SicConstants.GlobalFlagHasPatterns, 0),
            [new(SicOpcode.DrawPattern, new DrawPatternPayload(1, 0, 0, 1, 1)), new(SicOpcode.End, EndPayload.Instance)],
            Patterns: new Dictionary<ushort, SicPattern> { [1] = pattern });

        Assert.Contains(new SicProgramValidator().Validate(program).Errors, error => error.Contains("CLEAR is prohibited"));
    }

    [Fact]
    public void Renderer_UsesSourceOverAlphaComposition()
    {
        SicRenderer renderer = new();
        SicImage image = renderer.Render(1, 1,
        [
            new(SicOpcode.Clear, new ClearPayload(new(0, 0, 255, 255))),
            new(SicOpcode.FillRect, new FillRectPayload(0, 0, 1, 1, new(255, 0, 0, 128))),
            new(SicOpcode.End, EndPayload.Instance)
        ]);
        Assert.InRange(image.Pixels[0], (byte)127, (byte)129);
        Assert.Equal((byte)0, image.Pixels[1]);
        Assert.InRange(image.Pixels[2], (byte)126, (byte)128);
        Assert.Equal((byte)255, image.Pixels[3]);
    }

    [Fact]
    public void Renderer_ClampsHugeFiniteTransformedBoundsToCanvas()
    {
        SicImage image = new SicRenderer().Render(4, 4,
        [
            new(SicOpcode.Scale, new ScalePayload(1e10f, 1e10f)),
            new(SicOpcode.FillRect, new FillRectPayload(0, 0, 1, 1, new(1, 2, 3, 255))),
            new(SicOpcode.End, EndPayload.Instance)
        ]);

        Assert.Equal((byte)1, image.Pixels[0]);
        Assert.Equal((byte)1, image.Pixels[^4]);
    }

    [Fact]
    public void Renderer_BoundsAcyclicExponentialSymbolExpansionByTotalBudget()
    {
        Dictionary<ushort, SicSymbol> symbols = new();
        for (ushort id = 0; id < 8; id++)
        {
            DrawSymbolPayload next = new((ushort)(id + 1));
            symbols[id] = new(id, 0, 0, 1, 1,
                [new(SicOpcode.DrawSymbol, next), new(SicOpcode.DrawSymbol, next)]);
        }
        symbols[8] = new(8, 0, 0, 1, 1, [new(SicOpcode.FillRect, new FillRectPayload(0, 0, 1, 1, new(1, 2, 3, 255)))]);

        SicRenderer renderer = new(maximumExecutedInstructions: 20);
        Assert.Throws<InvalidOperationException>(() => renderer.Render(1, 1,
            [new(SicOpcode.DrawSymbol, new DrawSymbolPayload(0)), new(SicOpcode.End, EndPayload.Instance)], symbols));
    }

    private static byte[] Png(int width, int height, SicColor[] colors)
    {
        using MemoryStream output = new(); output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        byte[] ihdr = new byte[13]; BinaryPrimitives.WriteUInt32BigEndian(ihdr.AsSpan(0, 4), (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.AsSpan(4, 4), (uint)height); ihdr[8] = 8; ihdr[9] = 6;
        Chunk(output, "IHDR", ihdr);
        byte[] raw = new byte[(width * 4 + 1) * height]; int target = 0, source = 0;
        for (int y = 0; y < height; y++)
        {
            raw[target++] = 0;
            for (int x = 0; x < width; x++)
            {
                SicColor c = colors[source++]; raw[target++] = c.Red; raw[target++] = c.Green; raw[target++] = c.Blue; raw[target++] = c.Alpha;
            }
        }
        using MemoryStream compressed = new(); using (ZLibStream zlib = new(compressed, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(raw);
        Chunk(output, "IDAT", compressed.ToArray()); Chunk(output, "IEND", []); return output.ToArray();
    }

    private static void Chunk(Stream output, string type, byte[] payload)
    {
        Span<byte> length = stackalloc byte[4]; BinaryPrimitives.WriteUInt32BigEndian(length, (uint)payload.Length); output.Write(length);
        output.Write(System.Text.Encoding.ASCII.GetBytes(type)); output.Write(payload); output.Write(new byte[4]);
    }

    private sealed class NonSeekableReadStream(byte[] bytes) : Stream
    {
        private readonly MemoryStream _inner = new(bytes, writable: false);
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => _inner.Read(buffer);
        public override int ReadByte() => _inner.ReadByte();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) _inner.Dispose(); base.Dispose(disposing); }
    }
}
