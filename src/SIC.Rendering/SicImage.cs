using System.Text;
using SIC.Contracts.Models;

namespace SIC.Rendering;

public sealed class SicImage
{
    private readonly byte[] _pixels;

    public SicImage(uint width, uint height)
    {
        if (width == 0 || height == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Image dimensions must be greater than zero.");
        }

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

    public void FillRect(float x, float y, float width, float height, SicColor color)
    {
        int startX = Math.Clamp((int)MathF.Floor(x), 0, (int)Width);
        int startY = Math.Clamp((int)MathF.Floor(y), 0, (int)Height);
        int endX = Math.Clamp((int)MathF.Ceiling(x + width), 0, (int)Width);
        int endY = Math.Clamp((int)MathF.Ceiling(y + height), 0, (int)Height);

        for (int py = startY; py < endY; py++)
        {
            int rowStart = py * (int)Width * 4;
            for (int px = startX; px < endX; px++)
            {
                int idx = rowStart + (px * 4);
                _pixels[idx] = color.Red;
                _pixels[idx + 1] = color.Green;
                _pixels[idx + 2] = color.Blue;
                _pixels[idx + 3] = color.Alpha;
            }
        }
    }

    public byte[] ToPpmRgb()
    {
        StringBuilder header = new();
        header.Append("P6\n");
        header.Append(Width);
        header.Append(' ');
        header.Append(Height);
        header.Append("\n255\n");

        byte[] headerBytes = Encoding.ASCII.GetBytes(header.ToString());
        byte[] output = new byte[headerBytes.Length + ((int)Width * (int)Height * 3)];

        Buffer.BlockCopy(headerBytes, 0, output, 0, headerBytes.Length);

        int outputOffset = headerBytes.Length;
        for (int i = 0; i < _pixels.Length; i += 4)
        {
            output[outputOffset++] = _pixels[i];
            output[outputOffset++] = _pixels[i + 1];
            output[outputOffset++] = _pixels[i + 2];
        }

        return output;
    }

    public void SavePpm(string filePath)
    {
        File.WriteAllBytes(filePath, ToPpmRgb());
    }
}
