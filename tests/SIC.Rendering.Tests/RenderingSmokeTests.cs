using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Rendering.Tests;

public sealed class RenderingSmokeTests
{
    [Fact]
    public void RendererClearsCanvasWithOpaqueColor()
    {
        var image = new SicRenderer().Render(2, 2,
            [new(SicOpcode.Clear, new ClearPayload(new(10, 20, 30, 255))), new(SicOpcode.End, EndPayload.Instance)]);

        Assert.Equal([10, 20, 30, 255], image.Pixels[..4].ToArray());
        Assert.Equal([10, 20, 30, 255], image.Pixels[12..16].ToArray());
    }
}
