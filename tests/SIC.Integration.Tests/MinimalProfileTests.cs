using System.Buffers.Binary;
using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Format;
using SIC.Rendering;
using SIC.Validation;

namespace SIC.Integration.Tests;

public class MinimalProfileTests
{
    private static readonly SicColor Transparent = new(0, 0, 0, 0);
    private static readonly SicColor Red = new(255, 0, 0, 255);
    private static readonly SicColor Green = new(0, 255, 0, 255);

    [Fact]
    public void Renderer_RasterizesMinimalProfilePrimitivesAndGradient()
    {
        SicInstruction[] instructions =
        [
            Instruction(SicOpcode.Clear, new ClearPayload(Transparent)),
            Instruction(SicOpcode.FillRoundRect, new FillRoundRectPayload(0, 0, 4, 4, 1, Red)),
            Instruction(SicOpcode.FillCircle, new FillCirclePayload(6, 2, 2, Green)),
            Instruction(SicOpcode.FillPolygon, new FillPolygonPayload([new(0, 5), new(4, 5), new(0, 9)], new(0, 0, 255, 255))),
            Instruction(SicOpcode.FillLinearGradient, new FillLinearGradientPayload(5, 5, 4, 1, 5, 5, 9, 5, new(0, 0, 0, 255), new(255, 255, 255, 255))),
            Instruction(SicOpcode.End, EndPayload.Instance)
        ];

        SicImage image = new SicRenderer().Render(10, 10, instructions);

        AssertPixel(image, 0, 0, Red);
        AssertPixel(image, 6, 2, Green);
        AssertPixel(image, 1, 6, new SicColor(0, 0, 255, 255));
        Assert.InRange(Component(image, 5, 5, 0), (byte)25, (byte)40);
        Assert.InRange(Component(image, 8, 5, 0), (byte)215, (byte)230);
    }

    [Fact]
    public void Renderer_AppliesStateTransformClipAndSymbolInvocation()
    {
        SicSymbol symbol = new(7, 0, 0, 2, 2,
        [
            Instruction(SicOpcode.FillRect, new FillRectPayload(0, 0, 2, 2, Red))
        ]);
        SicInstruction[] instructions =
        [
            Instruction(SicOpcode.Clear, new ClearPayload(Transparent)),
            Instruction(SicOpcode.PushState, PushStatePayload.Instance),
            Instruction(SicOpcode.Translate, new TranslatePayload(2, 1)),
            Instruction(SicOpcode.Scale, new ScalePayload(2, 2)),
            Instruction(SicOpcode.SetClipRect, new SetClipRectPayload(0, 0, 1, 2)),
            Instruction(SicOpcode.DrawSymbol, new DrawSymbolPayload(7)),
            Instruction(SicOpcode.PopState, PopStatePayload.Instance),
            Instruction(SicOpcode.FillRect, new FillRectPayload(0, 0, 1, 1, Green)),
            Instruction(SicOpcode.End, EndPayload.Instance)
        ];

        SicImage image = new SicRenderer().Render(10, 8, instructions, new Dictionary<ushort, SicSymbol> { [7] = symbol });

        AssertPixel(image, 0, 0, Green);
        AssertPixel(image, 4, 2, Red);
        AssertPixel(image, 5, 4, Red);
        AssertPixel(image, 6, 2, Transparent);
    }

    [Fact]
    public void Loader_ParsesAllMinimalProfilePayloadsAndSymbolChunk()
    {
        byte[] symbolStream = Stream(InstructionBytes(0x04, FloatsAndColor([1, 1, 1], Red)));
        byte[] symbolPayload = new byte[24 + symbolStream.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(symbolPayload.AsSpan(0, 2), 9);
        WriteSingle(symbolPayload, 12, 2);
        WriteSingle(symbolPayload, 16, 2);
        BinaryPrimitives.WriteUInt32LittleEndian(symbolPayload.AsSpan(20, 4), (uint)symbolStream.Length);
        symbolStream.CopyTo(symbolPayload, 24);

        byte[] code = Stream(
            InstructionBytes(0x0F, []),
            InstructionBytes(0x11, Floats([1, 2])),
            InstructionBytes(0x12, Floats([2, 2])),
            InstructionBytes(0x14, Floats([0, 0, 4, 4])),
            InstructionBytes(0x03, FloatsAndColor([0, 0, 2, 2, 0.5f], Red)),
            InstructionBytes(0x06, PolygonPayload()),
            InstructionBytes(0x09, GradientPayload()),
            InstructionBytes(0x0E, [9, 0, 0, 0]),
            InstructionBytes(0x10, []),
            InstructionBytes(0x00, []));

        SicProgram program = new SicBinaryLoader().Load(FileBytes(symbolPayload, code));
        ValidationResult validation = new SicProgramValidator().Validate(program);

        Assert.True(validation.IsValid, string.Join(Environment.NewLine, validation.Errors));
        Assert.Single(program.SymbolTable);
        Assert.Collection(program.Instructions,
            i => Assert.IsType<PushStatePayload>(i.Payload),
            i => Assert.IsType<TranslatePayload>(i.Payload),
            i => Assert.IsType<ScalePayload>(i.Payload),
            i => Assert.IsType<SetClipRectPayload>(i.Payload),
            i => Assert.IsType<FillRoundRectPayload>(i.Payload),
            i => Assert.IsType<FillPolygonPayload>(i.Payload),
            i => Assert.IsType<FillLinearGradientPayload>(i.Payload),
            i => Assert.IsType<DrawSymbolPayload>(i.Payload),
            i => Assert.IsType<PopStatePayload>(i.Payload),
            i => Assert.IsType<EndPayload>(i.Payload));
    }

    [Fact]
    public void Validator_RejectsMissingAndCircularSymbols()
    {
        SicSymbol recursive = new(1, 0, 0, 1, 1, [Instruction(SicOpcode.DrawSymbol, new DrawSymbolPayload(1))]);
        SicProgram program = Program(
            [Instruction(SicOpcode.DrawSymbol, new DrawSymbolPayload(2)), Instruction(SicOpcode.End, EndPayload.Instance)],
            new Dictionary<ushort, SicSymbol> { [1] = recursive });

        ValidationResult result = new SicProgramValidator().Validate(program);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("missing symbol 2"));
        Assert.Contains(result.Errors, error => error.Contains("Circular symbol"));
    }

    private static SicInstruction Instruction(SicOpcode opcode, SIC.Contracts.Abstractions.ISicInstructionPayload payload) => new(opcode, payload);
    private static SicProgram Program(IReadOnlyList<SicInstruction> instructions, IReadOnlyDictionary<ushort, SicSymbol>? symbols = null) =>
        new(new SicHeader("SIC0", 0, 1, 1, 24, 10, 10, symbols?.Count > 0 ? 4u : 0, 0), instructions, Symbols: symbols);

    private static byte[] FileBytes(byte[] symbol, byte[] code)
    {
        using MemoryStream output = new();
        using BinaryWriter writer = new(output);
        writer.Write("SIC0"u8.ToArray()); writer.Write((byte)0); writer.Write((byte)1); writer.Write((byte)1); writer.Write((byte)24);
        writer.Write((uint)10); writer.Write((uint)10); writer.Write((uint)4); writer.Write((uint)0);
        WriteChunk(writer, "SYMB", symbol); WriteChunk(writer, "CODE", code);
        return output.ToArray();
    }

    private static void WriteChunk(BinaryWriter writer, string type, byte[] payload)
    {
        writer.Write(System.Text.Encoding.ASCII.GetBytes(type)); writer.Write((uint)payload.Length); writer.Write((ushort)1); writer.Write((ushort)0); writer.Write((uint)0); writer.Write(payload);
    }

    private static byte[] Stream(params byte[][] instructions) => instructions.SelectMany(bytes => bytes).ToArray();
    private static byte[] InstructionBytes(byte opcode, byte[] payload)
    {
        byte[] result = new byte[4 + payload.Length]; result[0] = opcode;
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(2, 2), (ushort)payload.Length); payload.CopyTo(result, 4); return result;
    }
    private static byte[] Floats(float[] values)
    {
        byte[] result = new byte[values.Length * 4]; for (int i = 0; i < values.Length; i++) WriteSingle(result, i * 4, values[i]); return result;
    }
    private static byte[] FloatsAndColor(float[] values, SicColor color) => Floats(values).Concat([color.Red, color.Green, color.Blue, color.Alpha]).ToArray();
    private static byte[] PolygonPayload() =>
    new byte[] { 3, 0, 0, 0 }.Concat(Floats([0, 0, 2, 0, 0, 2])).Concat<byte>([255, 0, 0, 255]).ToArray();
    private static byte[] GradientPayload() =>
        Floats([0, 0, 4, 4, 0, 0, 4, 0]).Concat<byte>([0, 0, 0, 255, 255, 255, 255, 255]).ToArray();
    private static void WriteSingle(byte[] bytes, int offset, float value) => BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(offset, 4), value);

    private static byte Component(SicImage image, int x, int y, int channel) => image.Pixels[(((y * (int)image.Width) + x) * 4) + channel];
    private static void AssertPixel(SicImage image, int x, int y, SicColor expected)
    {
        Assert.Equal(expected.Red, Component(image, x, y, 0)); Assert.Equal(expected.Green, Component(image, x, y, 1));
        Assert.Equal(expected.Blue, Component(image, x, y, 2)); Assert.Equal(expected.Alpha, Component(image, x, y, 3));
    }
}
