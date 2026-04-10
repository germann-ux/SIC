using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Rendering;

public sealed class SicRenderer
{
    public SicImage Render(uint width, uint height, IReadOnlyList<SicInstruction> instructions)
    {
        ArgumentNullException.ThrowIfNull(instructions);

        SicImage image = new(width, height);

        foreach (SicInstruction instruction in instructions)
        {
            switch (instruction.Payload)
            {
                case ClearPayload clear:
                    image.Clear(clear.Color);
                    break;
                case FillRectPayload fillRect:
                    image.FillRect(fillRect.X, fillRect.Y, fillRect.Width, fillRect.Height, fillRect.Color);
                    break;
            }
        }

        return image;
    }
}
