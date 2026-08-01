using System.Buffers.Binary;
using System.Text;
using SIC.Contracts.Abstractions;
using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Format;

public sealed class SicBinaryLoader
{
    private const ushort CriticalChunkFlag = 1;

    public SicProgram Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanSeek)
        {
            throw new SicFormatException("Input stream must be readable and seekable.");
        }

        Span<byte> headerBytes = stackalloc byte[SicConstants.HeaderSize];
        ReadExactly(stream, headerBytes, "SIC header is truncated.");
        SicHeader header = ParseHeader(headerBytes);

        string? metadata = null;
        byte[]? codePayload = null;
        Dictionary<ushort, SicSymbol> symbols = new();

        while (stream.Position < stream.Length)
        {
            Chunk chunk = ReadChunk(stream);
            ValidateChunkHeader(chunk);

            switch (chunk.Type)
            {
                case "META":
                    metadata = Encoding.UTF8.GetString(chunk.Payload);
                    break;
                case "SYMB":
                    SicSymbol symbol = ParseSymbol(chunk.Payload, header);
                    if (!symbols.TryAdd(symbol.Id, symbol))
                    {
                        throw new SicFormatException($"Duplicate symbol id {symbol.Id}.");
                    }
                    break;
                case "CODE":
                    if (codePayload is not null)
                    {
                        throw new SicFormatException("Multiple CODE chunks are not allowed.");
                    }
                    codePayload = chunk.Payload;
                    break;
                case "PLTE":
                    throw new SicFormatException("Palette chunks are not implemented in the minimal runtime.");
                default:
                    if ((chunk.Flags & CriticalChunkFlag) != 0)
                    {
                        throw new SicFormatException($"Unknown critical chunk '{chunk.Type}'.");
                    }
                    break;
            }
        }

        if (codePayload is null)
        {
            throw new SicFormatException("CODE chunk is required.");
        }

        List<SicInstruction> instructions = ParseInstructionStream(codePayload, header, allowEnd: true);
        return new SicProgram(header, instructions, metadata, symbols);
    }

    public SicProgram Load(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using MemoryStream stream = new(bytes, writable: false);
        return Load(stream);
    }

    private static SicHeader ParseHeader(ReadOnlySpan<byte> data)
    {
        return new SicHeader(
            Encoding.ASCII.GetString(data[..4]),
            data[4],
            data[5],
            data[6],
            data[7],
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(8, 4)),
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(12, 4)),
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(16, 4)),
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(20, 4)));
    }

    private static Chunk ReadChunk(Stream stream)
    {
        Span<byte> chunkHeader = stackalloc byte[16];
        ReadExactly(stream, chunkHeader, "Chunk header is truncated.");

        uint length = BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader.Slice(4, 4));
        if (length > int.MaxValue || length > stream.Length - stream.Position)
        {
            throw new SicFormatException("Chunk length exceeds the remaining input size.");
        }

        byte[] payload = new byte[(int)length];
        ReadExactly(stream, payload, "Chunk payload is truncated.");
        return new Chunk(
            Encoding.ASCII.GetString(chunkHeader[..4]),
            BinaryPrimitives.ReadUInt16LittleEndian(chunkHeader.Slice(8, 2)),
            BinaryPrimitives.ReadUInt16LittleEndian(chunkHeader.Slice(10, 2)),
            BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader.Slice(12, 4)),
            payload);
    }

    private static void ValidateChunkHeader(Chunk chunk)
    {
        if (chunk.Reserved != 0)
        {
            throw new SicFormatException($"Chunk '{chunk.Type}' reserved field must be zero.");
        }
        if ((chunk.Flags & ~CriticalChunkFlag) != 0)
        {
            throw new SicFormatException($"Chunk '{chunk.Type}' contains unsupported flags.");
        }
    }

    private static SicSymbol ParseSymbol(byte[] payload, SicHeader header)
    {
        if (payload.Length < 24)
        {
            throw new SicFormatException("SYMB payload is shorter than its 24-byte header.");
        }

        ushort id = BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(0, 2));
        ushort localFlags = BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(2, 2));
        float x = ReadSingle(payload, 4);
        float y = ReadSingle(payload, 8);
        float width = ReadSingle(payload, 12);
        float height = ReadSingle(payload, 16);
        uint streamLength = BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(20, 4));

        if (localFlags != 0)
        {
            throw new SicFormatException("SYMB LocalFlags must be zero in v0.1.");
        }
        if (streamLength != payload.Length - 24)
        {
            throw new SicFormatException("SYMB StreamLength does not match its payload.");
        }

        List<SicInstruction> instructions = ParseInstructionStream(payload.AsSpan(24).ToArray(), header, allowEnd: false);
        return new SicSymbol(id, x, y, width, height, instructions);
    }

    private static List<SicInstruction> ParseInstructionStream(byte[] bytes, SicHeader header, bool allowEnd)
    {
        bool usesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
        int offset = 0;
        List<SicInstruction> instructions = new();

        while (offset < bytes.Length)
        {
            if (bytes.Length - offset < 4)
            {
                throw new SicFormatException("Instruction header is truncated.");
            }

            SicOpcode opcode = (SicOpcode)bytes[offset];
            byte flags = bytes[offset + 1];
            ushort payloadLength = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + 2, 2));
            offset += 4;
            if (bytes.Length - offset < payloadLength)
            {
                throw new SicFormatException("Instruction payload is truncated.");
            }

            byte[] payload = bytes.AsSpan(offset, payloadLength).ToArray();
            offset += payloadLength;
            if (!allowEnd && opcode == SicOpcode.End)
            {
                throw new SicFormatException("END is prohibited inside a SYMB instruction stream.");
            }
            instructions.Add(new SicInstruction(opcode, ParsePayload(opcode, flags, payload, usesPalette)));
        }

        return instructions;
    }

    private static ISicInstructionPayload ParsePayload(SicOpcode opcode, byte flags, byte[] payload, bool usesPalette)
    {
        if (flags != 0)
        {
            throw new SicFormatException("Instruction flags are not supported in v0.1 minimal profile.");
        }

        return opcode switch
        {
            SicOpcode.End => ParseEmpty(payload, EndPayload.Instance, "END"),
            SicOpcode.Clear => new ClearPayload(ParseColor(payload, usesPalette)),
            SicOpcode.FillRect => ParseFillRect(payload, usesPalette),
            SicOpcode.FillRoundRect => ParseFillRoundRect(payload, usesPalette),
            SicOpcode.FillCircle => ParseFillCircle(payload, usesPalette),
            SicOpcode.FillPolygon => ParseFillPolygon(payload, usesPalette),
            SicOpcode.FillLinearGradient => ParseLinearGradient(payload, usesPalette),
            SicOpcode.DrawSymbol => ParseDrawSymbol(payload),
            SicOpcode.PushState => ParseEmpty(payload, PushStatePayload.Instance, "PUSH_STATE"),
            SicOpcode.PopState => ParseEmpty(payload, PopStatePayload.Instance, "POP_STATE"),
            SicOpcode.Translate => ParseTranslate(payload),
            SicOpcode.Scale => ParseScale(payload),
            SicOpcode.SetClipRect => ParseClip(payload),
            _ => new RawPayload(payload)
        };
    }

    private static T ParseEmpty<T>(byte[] payload, T value, string name) where T : ISicInstructionPayload
    {
        RequireLength(payload, 0, name);
        return value;
    }

    private static FillRectPayload ParseFillRect(byte[] p, bool palette)
    {
        RequireLength(p, palette ? 18 : 20, "FILL_RECT");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12), ParseColor(p[16..], palette));
    }

    private static FillRoundRectPayload ParseFillRoundRect(byte[] p, bool palette)
    {
        RequireLength(p, palette ? 22 : 24, "FILL_ROUND_RECT");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12), ReadSingle(p, 16), ParseColor(p[20..], palette));
    }

    private static FillCirclePayload ParseFillCircle(byte[] p, bool palette)
    {
        RequireLength(p, palette ? 14 : 16, "FILL_CIRCLE");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ParseColor(p[12..], palette));
    }

    private static FillPolygonPayload ParseFillPolygon(byte[] p, bool palette)
    {
        int colorLength = palette ? 2 : 4;
        if (p.Length < 4 + colorLength)
        {
            throw new SicFormatException("FILL_POLYGON payload is truncated.");
        }
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(0, 2));
        if (BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(2, 2)) != 0)
        {
            throw new SicFormatException("FILL_POLYGON reserved field must be zero.");
        }
        RequireLength(p, checked(4 + (count * 8) + colorLength), "FILL_POLYGON");
        List<SicPoint> points = new(count);
        for (int i = 0; i < count; i++)
        {
            points.Add(new SicPoint(ReadSingle(p, 4 + (i * 8)), ReadSingle(p, 8 + (i * 8))));
        }
        return new FillPolygonPayload(points, ParseColor(p[(4 + (count * 8))..], palette));
    }

    private static FillLinearGradientPayload ParseLinearGradient(byte[] p, bool palette)
    {
        RequireLength(p, palette ? 36 : 40, "FILL_LINEAR_GRADIENT");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12),
            ReadSingle(p, 16), ReadSingle(p, 20), ReadSingle(p, 24), ReadSingle(p, 28),
            ParseColor(p.AsSpan(32, palette ? 2 : 4).ToArray(), palette),
            ParseColor(p.AsSpan(32 + (palette ? 2 : 4), palette ? 2 : 4).ToArray(), palette));
    }

    private static DrawSymbolPayload ParseDrawSymbol(byte[] p)
    {
        RequireLength(p, 4, "DRAW_SYMBOL");
        if (BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(2, 2)) != 0)
        {
            throw new SicFormatException("DRAW_SYMBOL reserved field must be zero.");
        }
        return new DrawSymbolPayload(BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(0, 2)));
    }

    private static TranslatePayload ParseTranslate(byte[] p)
    {
        RequireLength(p, 8, "TRANSLATE");
        return new TranslatePayload(ReadSingle(p, 0), ReadSingle(p, 4));
    }

    private static ScalePayload ParseScale(byte[] p)
    {
        RequireLength(p, 8, "SCALE");
        return new ScalePayload(ReadSingle(p, 0), ReadSingle(p, 4));
    }

    private static SetClipRectPayload ParseClip(byte[] p)
    {
        RequireLength(p, 16, "SET_CLIP_RECT");
        return new SetClipRectPayload(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12));
    }

    private static SicColor ParseColor(byte[] bytes, bool usesPalette)
    {
        if (usesPalette)
        {
            throw new SicFormatException("Palette-based colors are not implemented in the minimal runtime.");
        }
        RequireLength(bytes, 4, "RGBA color");
        return new SicColor(bytes[0], bytes[1], bytes[2], bytes[3]);
    }

    private static float ReadSingle(byte[] bytes, int offset) =>
        BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(offset, 4));

    private static void RequireLength(byte[] payload, int expected, string name)
    {
        if (payload.Length != expected)
        {
            throw new SicFormatException($"{name} payload length must be {expected} bytes.");
        }
    }

    private static void ReadExactly(Stream stream, Span<byte> destination, string error)
    {
        try
        {
            stream.ReadExactly(destination);
        }
        catch (EndOfStreamException ex)
        {
            throw new SicFormatException(error, ex);
        }
    }

    private sealed record Chunk(string Type, ushort Flags, ushort Reserved, uint Crc32, byte[] Payload);
}
