using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Format;
using SIC.Rendering;

namespace SIC.Compiler;

public sealed class SicPngCompiler
{
    public SicCompilationResult Compile(byte[] pngBytes, bool requireSmallerThanSource = true)
    {
        ArgumentNullException.ThrowIfNull(pngBytes);
        SicImage image = new SicPngDecoder().Decode(pngBytes);
        List<SicInstruction> instructions = BuildExactRuns(image);
        SicHeader header = new(SicConstants.Magic, 0, 1, 1, 24, image.Width, image.Height, SicConstants.GlobalFlagUsesAlpha, 0);
        SicProgram program = new(header, instructions);
        byte[] bytes = new SicBinarySerializer().Serialize(program);
        if (requireSmallerThanSource && bytes.Length >= pngBytes.Length)
            return new(false, null, null, $"SIC output ({bytes.Length} bytes) is not smaller than PNG ({pngBytes.Length} bytes).", instructions.Count);
        return new(true, program, bytes, "Exact run-length structural compilation succeeded.", instructions.Count);
    }

    private static List<SicInstruction> BuildExactRuns(SicImage image)
    {
        List<SicInstruction> result = [new(SicOpcode.Clear, new ClearPayload(new SicColor(0, 0, 0, 0)))];
        ReadOnlySpan<byte> pixels = image.Pixels;
        for (int y = 0; y < image.Height; y++)
        {
            int x = 0;
            while (x < image.Width)
            {
                SicColor color = ReadColor(pixels, image.Width, x, y); int end = x + 1;
                while (end < image.Width && ReadColor(pixels, image.Width, end, y) == color) end++;
                if (color.Alpha != 0) result.Add(new(SicOpcode.FillRect, new FillRectPayload(x, y, end - x, 1, color)));
                x = end;
                if (result.Count >= SicConstants.MaximumInstructionsPerStream - 1)
                    throw new InvalidOperationException("PNG requires more instructions than the minimal profile permits.");
            }
        }
        result.Add(new(SicOpcode.End, EndPayload.Instance));
        return result;
    }

    private static SicColor ReadColor(ReadOnlySpan<byte> pixels, uint width, int x, int y)
    {
        int offset = ((y * (int)width) + x) * 4;
        return new(pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]);
    }
}
