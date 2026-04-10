using System.Buffers.Binary;
using SIC.Runtime;

namespace SIC.Integration.Tests;

public class MinimalPipelineTests
{
    [Fact]
    public void MinimalSicFile_LoadsValidatesExecutesAndRendersExpectedPixels()
    {
        byte[] sicBytes = BuildMinimalSic();

        SicExecutionPipeline pipeline = new();
        var image = pipeline.LoadValidateExecuteRender(sicBytes);

        Assert.Equal((uint)4, image.Width);
        Assert.Equal((uint)4, image.Height);

        ReadOnlySpan<byte> pixels = image.Pixels;

        // Pixel (0,0) remains from CLEAR (black opaque).
        Assert.Equal((byte)0, PixelComponent(pixels, 4, 0, 0, 0));
        Assert.Equal((byte)0, PixelComponent(pixels, 4, 0, 0, 1));
        Assert.Equal((byte)0, PixelComponent(pixels, 4, 0, 0, 2));
        Assert.Equal((byte)255, PixelComponent(pixels, 4, 0, 0, 3));

        // Pixel (1,1) is inside FILL_RECT (red opaque).
        Assert.Equal((byte)255, PixelComponent(pixels, 4, 1, 1, 0));
        Assert.Equal((byte)0, PixelComponent(pixels, 4, 1, 1, 1));
        Assert.Equal((byte)0, PixelComponent(pixels, 4, 1, 1, 2));
        Assert.Equal((byte)255, PixelComponent(pixels, 4, 1, 1, 3));
    }

    private static byte[] BuildMinimalSic()
    {
        byte[] instructionStream = BuildInstructionStream();

        using MemoryStream ms = new();
        using BinaryWriter bw = new(ms);

        // Header (24 bytes)
        bw.Write(new byte[] { (byte)'S', (byte)'I', (byte)'C', (byte)'0' });
        bw.Write((byte)0); // VersionMajor
        bw.Write((byte)1); // VersionMinor
        bw.Write((byte)1); // Endianness little
        bw.Write((byte)24); // HeaderSize
        bw.Write((uint)4); // CanvasWidth
        bw.Write((uint)4); // CanvasHeight
        bw.Write((uint)1); // GlobalFlags: USES_ALPHA
        bw.Write((uint)0); // Reserved

        // CODE chunk header (16 bytes)
        bw.Write(new byte[] { (byte)'C', (byte)'O', (byte)'D', (byte)'E' });
        bw.Write((uint)instructionStream.Length); // ChunkLength
        bw.Write((ushort)1); // ChunkFlags: CRITICAL
        bw.Write((ushort)0); // Reserved
        bw.Write((uint)0); // ChunkCrc32

        // CODE payload
        bw.Write(instructionStream);

        return ms.ToArray();
    }

    private static byte[] BuildInstructionStream()
    {
        using MemoryStream ms = new();
        using BinaryWriter bw = new(ms);

        // CLEAR color(0,0,0,255)
        bw.Write((byte)0x01); // Opcode
        bw.Write((byte)0x00); // InstrFlags
        bw.Write((ushort)4); // PayloadLength
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)255);

        // FILL_RECT x=1,y=1,w=2,h=2,color(255,0,0,255)
        bw.Write((byte)0x02); // Opcode
        bw.Write((byte)0x00); // InstrFlags
        bw.Write((ushort)20); // PayloadLength

        Span<byte> f32 = stackalloc byte[4];
        BinaryPrimitives.WriteSingleLittleEndian(f32, 1f);
        bw.Write(f32);
        BinaryPrimitives.WriteSingleLittleEndian(f32, 1f);
        bw.Write(f32);
        BinaryPrimitives.WriteSingleLittleEndian(f32, 2f);
        bw.Write(f32);
        BinaryPrimitives.WriteSingleLittleEndian(f32, 2f);
        bw.Write(f32);

        bw.Write((byte)255);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)255);

        // END
        bw.Write((byte)0x00); // Opcode
        bw.Write((byte)0x00); // InstrFlags
        bw.Write((ushort)0); // PayloadLength

        return ms.ToArray();
    }

    private static byte PixelComponent(ReadOnlySpan<byte> pixels, int width, int x, int y, int component)
    {
        int idx = ((y * width) + x) * 4 + component;
        return pixels[idx];
    }
}
