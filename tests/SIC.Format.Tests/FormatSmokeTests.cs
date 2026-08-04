using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Format;

namespace SIC.Format.Tests;

public sealed class FormatSmokeTests
{
    [Fact]
    public void SerializerWritesSicHeaderAndCodeChunkForMinimalProgram()
    {
        var program = new SicProgram(
            new(SicConstants.Magic, 0, 1, SicConstants.EndiannessLittle, SicConstants.HeaderSize, 1, 1, SicConstants.GlobalFlagUsesAlpha, 0),
            [new(SicOpcode.Clear, new ClearPayload(new(1, 2, 3, 255))), new(SicOpcode.End, EndPayload.Instance)]);

        byte[] bytes = new SicBinarySerializer().Serialize(program);

        Assert.Equal((byte)'S', bytes[0]);
        Assert.Contains((byte)'C', bytes);
        Assert.True(bytes.Length > SicConstants.HeaderSize);
    }
}
