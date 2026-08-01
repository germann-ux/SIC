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
}
