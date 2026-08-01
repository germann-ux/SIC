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
        if (!stream.CanRead)
        {
            throw new SicFormatException("Input stream is not readable.");
        }

        Span<byte> headerBytes = stackalloc byte[SicConstants.HeaderSize];
        ReadExactly(stream, headerBytes, "SIC header is truncated.");
        SicHeader header = ParseHeader(headerBytes);
        ValidateHeaderEnvelope(header);

        string? metadata = null;
        byte[]? codePayload = null;
        Dictionary<ushort, SicSymbol> symbols = new();
        Dictionary<ushort, SicPattern> patterns = new();
        IReadOnlyList<SicColor>? palette = null;
        int chunkCount = 0;

        while (TryReadChunk(stream, out Chunk chunk))
        {
            if (++chunkCount > SicConstants.MaximumChunks)
            {
                throw new SicFormatException($"File exceeds the {SicConstants.MaximumChunks} chunk limit.");
            }
            ValidateChunkHeader(chunk);

            switch (chunk.Type)
            {
                case "META":
                    if (metadata is not null) throw new SicFormatException("Multiple META chunks are not allowed.");
                    metadata = Encoding.UTF8.GetString(chunk.Payload);
                    break;
                case "SYMB":
                    if (codePayload is not null) throw new SicFormatException("SYMB must appear before CODE.");
                    bool symbolUsesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
                    if (symbolUsesPalette && palette is null)
                    {
                        throw new SicFormatException("PLTE must appear before palette-dependent SYMB chunks.");
                    }
                    SicSymbol symbol = ParseSymbol(chunk.Payload, header, palette ?? Array.Empty<SicColor>());
                    if (!symbols.TryAdd(symbol.Id, symbol))
                    {
                        throw new SicFormatException($"Duplicate symbol id {symbol.Id}.");
                    }
                    if (symbols.Count > SicConstants.MaximumSymbols)
                        throw new SicFormatException("Symbol count exceeds the operational limit.");
                    break;
                case "PATT":
                    if (codePayload is not null) throw new SicFormatException("PATT must appear before CODE.");
                    bool patternUsesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
                    if (patternUsesPalette && palette is null) throw new SicFormatException("PLTE must appear before palette-dependent PATT chunks.");
                    SicPattern pattern = ParsePattern(chunk.Payload, header, palette ?? Array.Empty<SicColor>());
                    if (!patterns.TryAdd(pattern.Id, pattern)) throw new SicFormatException($"Duplicate pattern id {pattern.Id}.");
                    if (patterns.Count > SicConstants.MaximumPatterns) throw new SicFormatException("Pattern count exceeds the operational limit.");
                    break;
                case "CODE":
                    if (codePayload is not null)
                    {
                        throw new SicFormatException("Multiple CODE chunks are not allowed.");
                    }
                    codePayload = chunk.Payload;
                    break;
                case "PLTE":
                    if (codePayload is not null || symbols.Count != 0 || patterns.Count != 0) throw new SicFormatException("PLTE must precede resources and CODE.");
                    if (palette is not null)
                    {
                        throw new SicFormatException("Multiple PLTE chunks are not allowed.");
                    }
                    palette = ParsePalette(chunk.Payload);
                    break;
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

        bool usesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
        if (usesPalette && palette is null)
        {
            throw new SicFormatException("USES_PALETTE requires exactly one PLTE chunk.");
        }

        IReadOnlyList<SicColor> resolvedPalette = palette ?? Array.Empty<SicColor>();
        List<SicInstruction> instructions = ParseInstructionStream(codePayload, usesPalette, resolvedPalette, allowEnd: true);
        return new SicProgram(header, instructions, metadata, symbols, resolvedPalette, patterns);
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

    private static void ValidateHeaderEnvelope(SicHeader header)
    {
        if (header.Magic != SicConstants.Magic || header.VersionMajor != SicConstants.VersionMajor
            || header.VersionMinor != SicConstants.VersionMinor || header.Endianness != SicConstants.EndiannessLittle
            || header.HeaderSize != SicConstants.HeaderSize || header.Reserved != 0)
            throw new SicFormatException("SIC header envelope is invalid or unsupported.");
        if (header.CanvasWidth == 0 || header.CanvasHeight == 0
            || header.CanvasWidth > SicConstants.MaximumCanvasDimension || header.CanvasHeight > SicConstants.MaximumCanvasDimension
            || (ulong)header.CanvasWidth * header.CanvasHeight > SicConstants.MaximumCanvasPixels)
            throw new SicFormatException("Canvas dimensions exceed the operational limits.");
        uint flags = SicConstants.GlobalFlagUsesAlpha | SicConstants.GlobalFlagUsesPalette | SicConstants.GlobalFlagHasSymbols | SicConstants.GlobalFlagHasPatterns;
        if ((header.GlobalFlags & ~flags) != 0) throw new SicFormatException("Header contains unsupported global flags.");
    }

    private static bool TryReadChunk(Stream stream, out Chunk chunk)
    {
        Span<byte> chunkHeader = stackalloc byte[16];
        int first = stream.ReadByte();
        if (first < 0)
        {
            chunk = null!;
            return false;
        }
        chunkHeader[0] = (byte)first;
        ReadExactly(stream, chunkHeader[1..], "Chunk header is truncated.");

        uint length = BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader.Slice(4, 4));
        if (length > SicConstants.MaximumChunkPayloadBytes)
        {
            throw new SicFormatException("Chunk payload exceeds the operational size limit.");
        }

        byte[] payload = new byte[(int)length];
        ReadExactly(stream, payload, "Chunk payload is truncated.");
        chunk = new Chunk(
            Encoding.ASCII.GetString(chunkHeader[..4]),
            BinaryPrimitives.ReadUInt16LittleEndian(chunkHeader.Slice(8, 2)),
            BinaryPrimitives.ReadUInt16LittleEndian(chunkHeader.Slice(10, 2)),
            BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader.Slice(12, 4)),
            payload);
        if (chunk.Crc32 != 0 && SicCrc32.Compute(payload) != chunk.Crc32)
        {
            throw new SicFormatException($"Chunk '{chunk.Type}' CRC32 does not match its payload.");
        }
        return true;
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

    private static SicSymbol ParseSymbol(byte[] payload, SicHeader header, IReadOnlyList<SicColor> palette)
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

        bool usesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
        List<SicInstruction> instructions = ParseInstructionStream(payload.AsSpan(24).ToArray(), usesPalette, palette, allowEnd: false);
        return new SicSymbol(id, x, y, width, height, instructions);
    }

    private static SicPattern ParsePattern(byte[] payload, SicHeader header, IReadOnlyList<SicColor> palette)
    {
        if (payload.Length < 16) throw new SicFormatException("PATT payload is shorter than its 16-byte header.");
        ushort id = BinaryPrimitives.ReadUInt16LittleEndian(payload);
        if (BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(2, 2)) != 0) throw new SicFormatException("PATT LocalFlags must be zero in v0.1.");
        float width = ReadSingle(payload, 4), height = ReadSingle(payload, 8);
        uint streamLength = BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(12, 4));
        if (streamLength != payload.Length - 16) throw new SicFormatException("PATT StreamLength does not match its payload.");
        bool usesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;
        return new(id, width, height, ParseInstructionStream(payload[16..], usesPalette, palette, allowEnd: false));
    }

    private static List<SicInstruction> ParseInstructionStream(byte[] bytes, bool usesPalette, IReadOnlyList<SicColor> palette, bool allowEnd)
    {
        int offset = 0;
        List<SicInstruction> instructions = new();

        while (offset < bytes.Length)
        {
            if (instructions.Count >= SicConstants.MaximumInstructionsPerStream)
            {
                throw new SicFormatException($"Instruction stream exceeds the {SicConstants.MaximumInstructionsPerStream} instruction limit.");
            }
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
            instructions.Add(new SicInstruction(opcode, ParsePayload(opcode, flags, payload, usesPalette, palette)));
            if (allowEnd && opcode == SicOpcode.End && offset != bytes.Length)
            {
                throw new SicFormatException("CODE contains bytes after its terminal END instruction.");
            }
        }

        return instructions;
    }

    private static ISicInstructionPayload ParsePayload(SicOpcode opcode, byte flags, byte[] payload, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        if (flags != 0)
        {
            throw new SicFormatException("Instruction flags are not supported in v0.1 minimal profile.");
        }

        return opcode switch
        {
            SicOpcode.End => ParseEmpty(payload, EndPayload.Instance, "END"),
            SicOpcode.Clear => new ClearPayload(ParseColor(payload, usesPalette, palette)),
            SicOpcode.FillRect => ParseFillRect(payload, usesPalette, palette),
            SicOpcode.FillRoundRect => ParseFillRoundRect(payload, usesPalette, palette),
            SicOpcode.FillCircle => ParseFillCircle(payload, usesPalette, palette),
            SicOpcode.FillPolygon => ParseFillPolygon(payload, usesPalette, palette),
            SicOpcode.FillLinearGradient => ParseLinearGradient(payload, usesPalette, palette),
            SicOpcode.DrawPattern => ParseDrawPattern(payload),
            SicOpcode.DrawSymbol => ParseDrawSymbol(payload),
            SicOpcode.PushState => ParseEmpty(payload, PushStatePayload.Instance, "PUSH_STATE"),
            SicOpcode.PopState => ParseEmpty(payload, PopStatePayload.Instance, "POP_STATE"),
            SicOpcode.Translate => ParseTranslate(payload),
            SicOpcode.Scale => ParseScale(payload),
            SicOpcode.SetClipRect => ParseClip(payload),
            _ => new RawPayload(payload)
        };
    }

    private static DrawPatternPayload ParseDrawPattern(byte[] p)
    {
        RequireLength(p, 20, "DRAW_PATTERN");
        if (BinaryPrimitives.ReadUInt16LittleEndian(p.AsSpan(2, 2)) != 0)
            throw new SicFormatException("DRAW_PATTERN reserved field must be zero.");
        return new(BinaryPrimitives.ReadUInt16LittleEndian(p), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12), ReadSingle(p, 16));
    }

    private static T ParseEmpty<T>(byte[] payload, T value, string name) where T : ISicInstructionPayload
    {
        RequireLength(payload, 0, name);
        return value;
    }

    private static FillRectPayload ParseFillRect(byte[] p, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        RequireLength(p, usesPalette ? 18 : 20, "FILL_RECT");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12), ParseColor(p[16..], usesPalette, palette));
    }

    private static FillRoundRectPayload ParseFillRoundRect(byte[] p, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        RequireLength(p, usesPalette ? 22 : 24, "FILL_ROUND_RECT");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12), ReadSingle(p, 16), ParseColor(p[20..], usesPalette, palette));
    }

    private static FillCirclePayload ParseFillCircle(byte[] p, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        RequireLength(p, usesPalette ? 14 : 16, "FILL_CIRCLE");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ParseColor(p[12..], usesPalette, palette));
    }

    private static FillPolygonPayload ParseFillPolygon(byte[] p, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        int colorLength = usesPalette ? 2 : 4;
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
        return new FillPolygonPayload(points, ParseColor(p[(4 + (count * 8))..], usesPalette, palette));
    }

    private static FillLinearGradientPayload ParseLinearGradient(byte[] p, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        int colorLength = usesPalette ? 2 : 4;
        RequireLength(p, 32 + (colorLength * 2), "FILL_LINEAR_GRADIENT");
        return new(ReadSingle(p, 0), ReadSingle(p, 4), ReadSingle(p, 8), ReadSingle(p, 12),
            ReadSingle(p, 16), ReadSingle(p, 20), ReadSingle(p, 24), ReadSingle(p, 28),
            ParseColor(p.AsSpan(32, colorLength).ToArray(), usesPalette, palette),
            ParseColor(p.AsSpan(32 + colorLength, colorLength).ToArray(), usesPalette, palette));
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

    private static SicColor ParseColor(byte[] bytes, bool usesPalette, IReadOnlyList<SicColor> palette)
    {
        if (usesPalette)
        {
            RequireLength(bytes, 2, "Palette color");
            ushort index = BinaryPrimitives.ReadUInt16LittleEndian(bytes);
            if (index >= palette.Count)
            {
                throw new SicFormatException($"Palette index {index} is out of range.");
            }
            return palette[index];
        }
        RequireLength(bytes, 4, "RGBA color");
        return new SicColor(bytes[0], bytes[1], bytes[2], bytes[3]);
    }

    private static IReadOnlyList<SicColor> ParsePalette(byte[] payload)
    {
        if (payload.Length < 4)
        {
            throw new SicFormatException("PLTE payload is truncated.");
        }
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(0, 2));
        ushort reserved = BinaryPrimitives.ReadUInt16LittleEndian(payload.AsSpan(2, 2));
        if (count == 0 || count > SicConstants.MaximumPaletteColors)
        {
            throw new SicFormatException("PLTE must contain at least one color within the configured limit.");
        }
        if (reserved != 0)
        {
            throw new SicFormatException("PLTE reserved field must be zero.");
        }
        RequireLength(payload, 4 + (count * 4), "PLTE");
        SicColor[] colors = new SicColor[count];
        for (int i = 0; i < count; i++)
        {
            int offset = 4 + (i * 4);
            colors[i] = new SicColor(payload[offset], payload[offset + 1], payload[offset + 2], payload[offset + 3]);
        }
        return colors;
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
