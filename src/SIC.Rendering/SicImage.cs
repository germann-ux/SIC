using System.Text;
using SIC.Contracts.Models;

namespace SIC.Rendering;

public sealed class SicImage
{
    private readonly byte[] _pixels;

    public SicImage(uint width, uint height)
    {
        if (width == 0 || height == 0) throw new ArgumentOutOfRangeException(nameof(width), "Image dimensions must be greater than zero.");
        if (width > SicConstants.MaximumCanvasDimension || height > SicConstants.MaximumCanvasDimension
            || (ulong)width * height > SicConstants.MaximumCanvasPixels)
            throw new ArgumentOutOfRangeException(nameof(width), "Image dimensions exceed SIC operational limits.");
        Width = width;
        Height = height;
        _pixels = new byte[checked((int)(width * height * 4))];
    }

    public uint Width { get; }
    public uint Height { get; }
    public ReadOnlySpan<byte> Pixels => _pixels;

    public void Clear(SicColor color)
    {
        for (int i = 0; i < _pixels.Length; i += 4)
        {
            _pixels[i] = color.Red;
            _pixels[i + 1] = color.Green;
            _pixels[i + 2] = color.Blue;
            _pixels[i + 3] = color.Alpha;
        }
    }

    public void BlendPixel(int x, int y, SicColor source)
    {
        if ((uint)x >= Width || (uint)y >= Height) return;
        int index = ((y * (int)Width) + x) * 4;
        float sourceAlpha = source.Alpha / 255f;
        float destinationAlpha = _pixels[index + 3] / 255f;
        float outputAlpha = sourceAlpha + (destinationAlpha * (1f - sourceAlpha));

        if (outputAlpha <= 0)
        {
            _pixels[index] = _pixels[index + 1] = _pixels[index + 2] = _pixels[index + 3] = 0;
            return;
        }

        _pixels[index] = Composite(source.Red, _pixels[index], sourceAlpha, destinationAlpha, outputAlpha);
        _pixels[index + 1] = Composite(source.Green, _pixels[index + 1], sourceAlpha, destinationAlpha, outputAlpha);
        _pixels[index + 2] = Composite(source.Blue, _pixels[index + 2], sourceAlpha, destinationAlpha, outputAlpha);
        _pixels[index + 3] = ToByte(outputAlpha * 255f);
    }

    public byte[] ToPpmRgb()
    {
        byte[] header = Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
        byte[] output = new byte[header.Length + checked((int)(Width * Height * 3))];
        Buffer.BlockCopy(header, 0, output, 0, header.Length);
        int target = header.Length;
        for (int i = 0; i < _pixels.Length; i += 4)
        {
            output[target++] = _pixels[i];
            output[target++] = _pixels[i + 1];
            output[target++] = _pixels[i + 2];
        }
        return output;
    }

    public void SavePpm(string filePath) => File.WriteAllBytes(filePath, ToPpmRgb());

    private static byte Composite(byte source, byte destination, float sourceAlpha, float destinationAlpha, float outputAlpha) =>
        ToByte(((source * sourceAlpha) + (destination * destinationAlpha * (1f - sourceAlpha))) / outputAlpha);

    private static byte ToByte(float value) => (byte)Math.Clamp((int)MathF.Round(value), 0, 255);
}
