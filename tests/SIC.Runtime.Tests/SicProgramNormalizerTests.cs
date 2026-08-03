using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Runtime.Tests;

public sealed class SicProgramNormalizerTests
{
    [Fact]
    public void Normalize_RoundTripsThroughSemanticCoreAndDetachesMutablePayloads()
    {
        byte[] rawData = [1, 2, 3];
        SicPoint[] points = [new(0, 0), new(2, 0), new(0, 2)];
        SicProgram source = ProgramWith(
            new(SicOpcode.FillPolygon, new FillPolygonPayload(points, new SicColor(1, 2, 3, 255))),
            new(SicOpcode.FillEllipse, new RawPayload(rawData)),
            new(SicOpcode.End, EndPayload.Instance));

        SicProgram normalized = new SicProgramNormalizer().Normalize(source);
        rawData[0] = 99;
        points[0] = new SicPoint(99, 99);

        FillPolygonPayload polygon = Assert.IsType<FillPolygonPayload>(normalized.Instructions[0].Payload);
        RawPayload raw = Assert.IsType<RawPayload>(normalized.Instructions[1].Payload);
        Assert.Equal(new SicPoint(0, 0), polygon.Points[0]);
        Assert.Equal((byte)1, raw.Data[0]);
        Assert.NotSame(source.Instructions, normalized.Instructions);
    }

    [Fact]
    public void Normalize_PreservesInvalidContractForValidatorToReport()
    {
        SicInstruction malformed = new(SicOpcode.FillCircle, new DrawSymbolPayload(7));

        SicProgram normalized = new SicProgramNormalizer().Normalize(
            ProgramWith(malformed, new(SicOpcode.End, EndPayload.Instance)));

        Assert.Equal(SicOpcode.FillCircle, normalized.Instructions[0].Opcode);
        Assert.Same(malformed.Payload, normalized.Instructions[0].Payload);
    }

    private static SicProgram ProgramWith(params SicInstruction[] instructions) =>
        new(
            new SicHeader(SicConstants.Magic, SicConstants.VersionMajor, SicConstants.VersionMinor,
                SicConstants.EndiannessLittle, SicConstants.HeaderSize, 4, 4, 0, 0),
            instructions);
}
