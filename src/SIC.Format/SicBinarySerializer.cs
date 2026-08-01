using System.Buffers.Binary;
using System.Text;
using SIC.Contracts.Abstractions;
using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Format;

public sealed class SicBinarySerializer
{
    public byte[] Serialize(SicProgram program, bool includeCrc = true)
    {
        ArgumentNullException.ThrowIfNull(program);
        using MemoryStream output = new();
        WriteHeader(output, program.Header);
        if (program.MetadataJson is not null) WriteChunk(output, "META", Encoding.UTF8.GetBytes(program.MetadataJson), critical: false, includeCrc);
        if (UsesPalette(program)) WriteChunk(output, "PLTE", WritePalette(program.ColorPalette), critical: true, includeCrc);
        foreach (SicSymbol symbol in program.SymbolTable.Values.OrderBy(symbol => symbol.Id))
        {
            WriteChunk(output, "SYMB", WriteSymbol(symbol, program), critical: true, includeCrc);
        }
        foreach (SicPattern pattern in program.PatternTable.Values.OrderBy(pattern => pattern.Id))
        {
            WriteChunk(output, "PATT", WritePattern(pattern, program), critical: true, includeCrc);
        }
        WriteChunk(output, "CODE", WriteInstructionStream(program.Instructions, program, allowEnd: true), critical: true, includeCrc);
        return output.ToArray();
    }

    public void Serialize(SicProgram program, Stream output, bool includeCrc = true)
    {
        ArgumentNullException.ThrowIfNull(output);
        byte[] bytes = Serialize(program, includeCrc);
        output.Write(bytes);
    }

    private static void WriteHeader(Stream output, SicHeader header)
    {
        Span<byte> bytes = stackalloc byte[SicConstants.HeaderSize];
        Encoding.ASCII.GetBytes(header.Magic, bytes[..4]);
        bytes[4] = header.VersionMajor; bytes[5] = header.VersionMinor; bytes[6] = header.Endianness; bytes[7] = header.HeaderSize;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(8, 4), header.CanvasWidth);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(12, 4), header.CanvasHeight);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(16, 4), header.GlobalFlags);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(20, 4), header.Reserved);
        output.Write(bytes);
    }

    private static byte[] WritePalette(IReadOnlyList<SicColor> palette)
    {
        if (palette.Count is 0 or > ushort.MaxValue) throw new SicFormatException("Palette count is outside the v0.1 range.");
        byte[] bytes = new byte[4 + (palette.Count * 4)];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0, 2), (ushort)palette.Count);
        for (int i = 0; i < palette.Count; i++)
        {
            int offset = 4 + (i * 4); SicColor color = palette[i];
            bytes[offset] = color.Red; bytes[offset + 1] = color.Green; bytes[offset + 2] = color.Blue; bytes[offset + 3] = color.Alpha;
        }
        return bytes;
    }

    private static byte[] WriteSymbol(SicSymbol symbol, SicProgram program)
    {
        byte[] stream = WriteInstructionStream(symbol.Instructions, program, allowEnd: false);
        byte[] bytes = new byte[24 + stream.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0, 2), symbol.Id);
        WriteSingle(bytes, 4, symbol.BoundsX); WriteSingle(bytes, 8, symbol.BoundsY);
        WriteSingle(bytes, 12, symbol.BoundsWidth); WriteSingle(bytes, 16, symbol.BoundsHeight);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(20, 4), (uint)stream.Length);
        stream.CopyTo(bytes, 24);
        return bytes;
    }

    private static byte[] WritePattern(SicPattern pattern, SicProgram program)
    {
        byte[] stream = WriteInstructionStream(pattern.Instructions, program, allowEnd: false);
        byte[] bytes = new byte[16 + stream.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, pattern.Id);
        WriteSingle(bytes, 4, pattern.TileWidth); WriteSingle(bytes, 8, pattern.TileHeight);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(12, 4), (uint)stream.Length);
        stream.CopyTo(bytes, 16);
        return bytes;
    }

    private static byte[] WriteInstructionStream(IReadOnlyList<SicInstruction> instructions, SicProgram program, bool allowEnd)
    {
        using MemoryStream output = new();
        Span<byte> length = stackalloc byte[2];
        foreach (SicInstruction instruction in instructions)
        {
            if (!allowEnd && instruction.Opcode == SicOpcode.End) throw new SicFormatException("END cannot be serialized inside SYMB.");
            byte[] payload = WritePayload(instruction, program);
            if (payload.Length > ushort.MaxValue) throw new SicFormatException($"{instruction.Opcode} payload exceeds u16 length.");
            output.WriteByte((byte)instruction.Opcode); output.WriteByte(0);
            BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)payload.Length); output.Write(length); output.Write(payload);
        }
        return output.ToArray();
    }

    private static byte[] WritePayload(SicInstruction instruction, SicProgram program)
    {
        return instruction.Payload switch
        {
            EndPayload or PushStatePayload or PopStatePayload => Array.Empty<byte>(),
            ClearPayload value => Color(value.Color, program),
            FillRectPayload value => FloatsAndColors([value.X, value.Y, value.Width, value.Height], [value.Color], program),
            FillRoundRectPayload value => FloatsAndColors([value.X, value.Y, value.Width, value.Height, value.Radius], [value.Color], program),
            FillCirclePayload value => FloatsAndColors([value.CenterX, value.CenterY, value.Radius], [value.Color], program),
            FillPolygonPayload value => Polygon(value, program),
            FillLinearGradientPayload value => FloatsAndColors([value.RegionX, value.RegionY, value.RegionWidth, value.RegionHeight, value.X0, value.Y0, value.X1, value.Y1], [value.Color0, value.Color1], program),
            DrawPatternPayload value => DrawPattern(value),
            DrawSymbolPayload value => DrawSymbol(value),
            TranslatePayload value => Floats([value.DeltaX, value.DeltaY]),
            ScalePayload value => Floats([value.ScaleX, value.ScaleY]),
            SetClipRectPayload value => Floats([value.X, value.Y, value.Width, value.Height]),
            _ => throw new SicFormatException($"Cannot serialize payload for {instruction.Opcode} in the minimal profile.")
        };
    }

    private static byte[] Polygon(FillPolygonPayload value, SicProgram program)
    {
        if (value.Points.Count > ushort.MaxValue) throw new SicFormatException("Polygon contains too many vertices.");
        byte[] color = Color(value.Color, program);
        byte[] bytes = new byte[4 + (value.Points.Count * 8) + color.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0, 2), (ushort)value.Points.Count);
        for (int i = 0; i < value.Points.Count; i++)
        {
            WriteSingle(bytes, 4 + (i * 8), value.Points[i].X); WriteSingle(bytes, 8 + (i * 8), value.Points[i].Y);
        }
        color.CopyTo(bytes, 4 + (value.Points.Count * 8));
        return bytes;
    }

    private static byte[] DrawSymbol(DrawSymbolPayload value)
    {
        byte[] bytes = new byte[4]; BinaryPrimitives.WriteUInt16LittleEndian(bytes, value.SymbolId); return bytes;
    }

    private static byte[] DrawPattern(DrawPatternPayload value)
    {
        byte[] bytes = new byte[20];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, value.PatternId);
        WriteSingle(bytes, 4, value.X); WriteSingle(bytes, 8, value.Y);
        WriteSingle(bytes, 12, value.Width); WriteSingle(bytes, 16, value.Height);
        return bytes;
    }

    private static byte[] FloatsAndColors(float[] values, SicColor[] colors, SicProgram program) =>
        Floats(values).Concat(colors.SelectMany(color => Color(color, program))).ToArray();

    private static byte[] Floats(float[] values)
    {
        byte[] bytes = new byte[values.Length * 4]; for (int i = 0; i < values.Length; i++) WriteSingle(bytes, i * 4, values[i]); return bytes;
    }

    private static byte[] Color(SicColor color, SicProgram program)
    {
        if (!UsesPalette(program)) return [color.Red, color.Green, color.Blue, color.Alpha];
        int index = program.ColorPalette.IndexOf(color);
        if (index < 0) throw new SicFormatException("Instruction color is absent from PLTE.");
        byte[] bytes = new byte[2]; BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)index); return bytes;
    }

    private static bool UsesPalette(SicProgram program) => (program.Header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
    private static void WriteSingle(byte[] bytes, int offset, float value) => BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(offset, 4), value);

    private static void WriteChunk(Stream output, string type, byte[] payload, bool critical, bool includeCrc)
    {
        Span<byte> header = stackalloc byte[16]; Encoding.ASCII.GetBytes(type, header[..4]);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(4, 4), (uint)payload.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(header.Slice(8, 2), critical ? (ushort)1 : (ushort)0);
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(12, 4), includeCrc ? SicCrc32.Compute(payload) : 0);
        output.Write(header); output.Write(payload);
    }
}

internal static class SicListExtensions
{
    public static int IndexOf<T>(this IReadOnlyList<T> values, T value)
    {
        for (int i = 0; i < values.Count; i++) if (EqualityComparer<T>.Default.Equals(values[i], value)) return i;
        return -1;
    }
}
