using SIC.Contracts.Models;

namespace SIC.Contracts.Tests;

public sealed class ContractSmokeTests
{
    [Fact]
    public void MinimalProfileConstantsStayWithinDeclaredOperationalEnvelope()
    {
        Assert.Equal("SIC0", SicConstants.Magic);
        Assert.Equal(24, SicConstants.HeaderSize);
        Assert.True(SicConstants.MaximumCanvasDimension > 0);
        Assert.True(SicConstants.MaximumCanvasPixels >= (ulong)SicConstants.MaximumCanvasDimension);
    }
}
