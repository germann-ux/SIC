using System.Buffers.Binary;
using System.IO.Compression;
using SIC.Contracts.Models;
using SIC.Rendering;

namespace SIC.Compiler;

public sealed class SicPngDecoder
{
    private static ReadOnlySpan<byte> Signature => [137, 80, 78, 71, 13, 10, 26, 10];

    public SicImage Decode(ReadOnlySpan<byte> png)
    {
        if (png.Length < 8 || !png[..8].SequenceEqual(Signature)) throw new InvalidDataException("Input is not a PNG file.");
        int offset = 8; uint width = 0, height = 0; byte colorType = 0; byte bitDepth = 0, interlace = 0;
        using MemoryStream compressed = new();
        while (offset < png.Length)
        {
            if (png.Length - offset < 12) throw new InvalidDataException("PNG chunk is truncated.");
            uint length = BinaryPrimitives.ReadUInt32BigEndian(png.Slice(offset, 4)); offset += 4;
            if (length > int.MaxValue || png.Length - offset < length + 8) throw new InvalidDataException("PNG chunk length is invalid.");
            string type = System.Text.Encoding.ASCII.GetString(png.Slice(offset, 4)); offset += 4;
            ReadOnlySpan<byte> payload = png.Slice(offset, (int)length); offset += (int)length + 4;
            if (type == "IHDR")
            {
                if (payload.Length != 13) throw new InvalidDataException("PNG IHDR length is invalid.");
                width = BinaryPrimitives.ReadUInt32BigEndian(payload[..4]); height = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(4, 4));
                bitDepth = payload[8]; colorType = payload[9]; interlace = payload[12];
            }
            else if (type == "IDAT") compressed.Write(payload);
            else if (type == "IEND") break;
        }
        if (width == 0 || height == 0) throw new InvalidDataException("PNG has no valid IHDR.");
        if (bitDepth != 8 || interlace != 0 || colorType is not (0 or 2 or 6))
            throw new NotSupportedException("The minimal PNG compiler supports non-interlaced 8-bit grayscale, RGB, and RGBA PNG files.");
        int channels = colorType switch { 0 => 1, 2 => 3, _ => 4 };
        int stride = checked((int)width * channels);
        byte[] inflated = new byte[checked((stride + 1) * (int)height)];
        compressed.Position = 0;
        using (ZLibStream zlib = new(compressed, CompressionMode.Decompress)) zlib.ReadExactly(inflated);
        byte[] previous = new byte[stride]; byte[] current = new byte[stride]; SicImage image = new(width, height);
        int source = 0;
        for (int y = 0; y < height; y++)
        {
            byte filter = inflated[source++];
            for (int x = 0; x < stride; x++)
            {
                byte raw = inflated[source++]; byte left = x >= channels ? current[x - channels] : (byte)0; byte up = previous[x]; byte upperLeft = x >= channels ? previous[x - channels] : (byte)0;
                current[x] = filter switch
                {
                    0 => raw, 1 => unchecked((byte)(raw + left)), 2 => unchecked((byte)(raw + up)),
                    3 => unchecked((byte)(raw + ((left + up) / 2))), 4 => unchecked((byte)(raw + Paeth(left, up, upperLeft))),
                    _ => throw new InvalidDataException($"Unsupported PNG filter {filter}.")
                };
            }
            for (int x = 0; x < width; x++)
            {
                int pixel = x * channels;
                SicColor color = colorType switch
                {
                    0 => new(current[pixel], current[pixel], current[pixel], 255),
                    2 => new(current[pixel], current[pixel + 1], current[pixel + 2], 255),
                    _ => new(current[pixel], current[pixel + 1], current[pixel + 2], current[pixel + 3])
                };
                image.BlendPixel(x, y, color);
            }
            (previous, current) = (current, previous);
        }
        return image;
    }

    private static byte Paeth(byte a, byte b, byte c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
