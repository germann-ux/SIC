using System.Buffers.Binary;
using System.Text;
using SIC.Contracts.Abstractions;
using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Format;

public sealed class SicBinaryLoader
{
    public SicProgram Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanRead)
        {
            throw new SicFormatException("Input stream is not readable.");
        }

        Span<byte> headerBytes = stackalloc byte[SicConstants.HeaderSize];
        stream.ReadExactly(headerBytes);

        SicHeader header = ParseHeader(headerBytes);

        string? metadata = null;
        byte[]? codePayload = null;

        while (stream.Position < stream.Length)
        {
            Chunk chunk = ReadChunk(stream);

            switch (chunk.Type)
            {
                case "META":
                    metadata = Encoding.UTF8.GetString(chunk.Payload);
                    break;
                case "CODE":
                    if (codePayload is not null)
                    {
                        throw new SicFormatException("Multiple CODE chunks are not allowed.");
                    }

                    codePayload = chunk.Payload;
                    break;
            }
        }

        if (codePayload is null)
        {
            throw new SicFormatException("CODE chunk is required.");
        }

        List<SicInstruction> instructions = ParseInstructionStream(codePayload, header);
        return new SicProgram(header, instructions, metadata);
    }

    public SicProgram Load(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using MemoryStream stream = new(bytes, writable: false);
        return Load(stream);
    }

    private static SicHeader ParseHeader(ReadOnlySpan<byte> data)
    {
        string magic = Encoding.ASCII.GetString(data.Slice(0, 4));

        byte versionMajor = data[4];
        byte versionMinor = data[5];
        byte endianness = data[6];
        byte headerSize = data[7];

        uint canvasWidth = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(8, 4));
        uint canvasHeight = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(12, 4));
        uint globalFlags = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(16, 4));
        uint reserved = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(20, 4));

        return new SicHeader(
            magic,
            versionMajor,
            versionMinor,
            endianness,
            headerSize,
            canvasWidth,
            canvasHeight,
            globalFlags,
            reserved);
    }

    private static Chunk ReadChunk(Stream stream)
    {
        Span<byte> chunkHeader = stackalloc byte[16];
        stream.ReadExactly(chunkHeader);

        string type = Encoding.ASCII.GetString(chunkHeader.Slice(0, 4));
        uint length = BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader.Slice(4, 4));
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(chunkHeader.Slice(8, 2));
        ushort reserved = BinaryPrimitives.ReadUInt16LittleEndian(chunkHeader.Slice(10, 2));
        uint crc32 = BinaryPrimitives.ReadUInt32LittleEndian(chunkHeader.Slice(12, 4));

        if (length > int.MaxValue)
        {
            throw new SicFormatException("Chunk length exceeds supported size.");
        }

        byte[] payload = new byte[length];
        if (length > 0)
        {
            stream.ReadExactly(payload);
        }

        return new Chunk(type, flags, reserved, crc32, payload);
    }

    private static List<SicInstruction> ParseInstructionStream(byte[] streamBytes, SicHeader header)
    {
        bool usesPalette = (header.GlobalFlags & SicConstants.GlobalFlagUsesPalette) != 0;

        int offset = 0;
        List<SicInstruction> instructions = new();

        while (offset < streamBytes.Length)
        {
            if (streamBytes.Length - offset < 4)
            {
                throw new SicFormatException("Instruction header is truncated.");
            }

            byte opcodeValue = streamBytes[offset];
            byte instrFlags = streamBytes[offset + 1];
            ushort payloadLength = BinaryPrimitives.ReadUInt16LittleEndian(streamBytes.AsSpan(offset + 2, 2));
            offset += 4;

            if (streamBytes.Length - offset < payloadLength)
            {
                throw new SicFormatException("Instruction payload is truncated.");
            }

            byte[] payloadBytes = payloadLength == 0
                ? Array.Empty<byte>()
                : streamBytes.AsSpan(offset, payloadLength).ToArray();

            offset += payloadLength;

            SicOpcode opcode = (SicOpcode)opcodeValue;
            instructions.Add(new SicInstruction(opcode, ParsePayload(opcode, instrFlags, payloadBytes, usesPalette)));
        }

        return instructions;
    }

    private static ISicInstructionPayload ParsePayload(SicOpcode opcode, byte instrFlags, byte[] payloadBytes, bool usesPalette)
    {
        if (instrFlags != 0)
        {
            throw new SicFormatException("Instruction flags are not supported in v0.1 minimal profile.");
        }

        return opcode switch
        {
            SicOpcode.End => ParseEndPayload(payloadBytes),
            SicOpcode.Clear => ParseClearPayload(payloadBytes, usesPalette),
            SicOpcode.FillRect => ParseFillRectPayload(payloadBytes, usesPalette),
            _ => new RawPayload(payloadBytes)
        };
    }

    private static EndPayload ParseEndPayload(byte[] payloadBytes)
    {
        if (payloadBytes.Length != 0)
        {
            throw new SicFormatException("END payload length must be zero.");
        }

        return EndPayload.Instance;
    }

    private static ClearPayload ParseClearPayload(byte[] payloadBytes, bool usesPalette)
    {
        SicColor color = ParseColor(payloadBytes, usesPalette);
        return new ClearPayload(color);
    }

    private static FillRectPayload ParseFillRectPayload(byte[] payloadBytes, bool usesPalette)
    {
        int expectedLength = usesPalette ? 18 : 20;
        if (payloadBytes.Length != expectedLength)
        {
            throw new SicFormatException($"FILL_RECT payload length must be {expectedLength} bytes.");
        }

        float x = BinaryPrimitives.ReadSingleLittleEndian(payloadBytes.AsSpan(0, 4));
        float y = BinaryPrimitives.ReadSingleLittleEndian(payloadBytes.AsSpan(4, 4));
        float width = BinaryPrimitives.ReadSingleLittleEndian(payloadBytes.AsSpan(8, 4));
        float height = BinaryPrimitives.ReadSingleLittleEndian(payloadBytes.AsSpan(12, 4));

        SicColor color = ParseColor(payloadBytes.AsSpan(16).ToArray(), usesPalette);
        return new FillRectPayload(x, y, width, height, color);
    }

    private static SicColor ParseColor(byte[] colorBytes, bool usesPalette)
    {
        if (usesPalette)
        {
            throw new SicFormatException("Palette-based colors are not implemented in the minimal runtime.");
        }

        if (colorBytes.Length != 4)
        {
            throw new SicFormatException("RGBA color must be 4 bytes.");
        }

        return new SicColor(colorBytes[0], colorBytes[1], colorBytes[2], colorBytes[3]);
    }

    private sealed record Chunk(
        string Type,
        ushort Flags,
        ushort Reserved,
        uint Crc32,
        byte[] Payload);
}
