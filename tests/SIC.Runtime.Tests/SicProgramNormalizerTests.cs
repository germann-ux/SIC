using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;
using SIC.Core.FSharp;
using Xunit;

namespace SIC.Runtime.Tests;

public sealed class SicProgramNormalizerTests
{
    private static readonly SicColor Red = new(255, 0, 0, 255);

    [Fact]
    public void SemanticCore_ExportsOnlyTheContractBasedService()
    {
        Type[] exportedTypes = typeof(SemanticProgramNormalizer).Assembly.GetExportedTypes();

        Assert.Contains(typeof(SemanticProgramNormalizer), exportedTypes);
        Assert.DoesNotContain(exportedTypes, type =>
            type.Name.Contains("SemanticInstruction", StringComparison.Ordinal) ||
            type.Name.Contains("SemanticContractMapper", StringComparison.Ordinal) ||
            type.Name.Contains("SemanticRules", StringComparison.Ordinal));
    }

    [Fact]
    public void Normalize_RoundTripsEverySupportedInstructionContract()
    {
        SicInstruction[] contracts =
        [
            new(SicOpcode.Clear, new ClearPayload(Red)),
            new(SicOpcode.FillRect, new FillRectPayload(1, 2, 3, 4, Red)),
            new(SicOpcode.FillRoundRect, new FillRoundRectPayload(1, 2, 3, 4, 1, Red)),
            new(SicOpcode.FillCircle, new FillCirclePayload(2, 3, 1, Red)),
            new(SicOpcode.FillPolygon, new FillPolygonPayload(
                [new SicPoint(0, 0), new SicPoint(2, 0), new SicPoint(0, 2)], Red)),
            new(SicOpcode.FillLinearGradient, new FillLinearGradientPayload(
                0, 0, 4, 4, 0, 0, 4, 4, Red, new SicColor(0, 0, 255, 255))),
            new(SicOpcode.PushState, PushStatePayload.Instance),
            new(SicOpcode.PopState, PopStatePayload.Instance),
            new(SicOpcode.Translate, new TranslatePayload(1, 2)),
            new(SicOpcode.Scale, new ScalePayload(2, 3)),
            new(SicOpcode.SetClipRect, new SetClipRectPayload(0, 0, 3, 4)),
            new(SicOpcode.DrawSymbol, new DrawSymbolPayload(3)),
            new(SicOpcode.DrawPattern, new DrawPatternPayload(4, 0, 0, 3, 4)),
            new(SicOpcode.End, EndPayload.Instance)
        ];

        SicProgram normalized = new SicProgramNormalizer().Normalize(ProgramWith(contracts));

        Assert.Equal(contracts.Length, normalized.Instructions.Count);
        for (int index = 0; index < contracts.Length; index++)
        {
            SicInstruction expected = contracts[index];
            SicInstruction actual = normalized.Instructions[index];
            Assert.Equal(expected.Opcode, actual.Opcode);
            Assert.IsType(expected.Payload.GetType(), actual.Payload);
            if (expected.Payload is not FillPolygonPayload)
            {
                Assert.Equal(expected.Payload, actual.Payload);
            }
        }
    }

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

    [Fact]
    public void Normalize_DetachesInstructionsNestedInSymbolsAndPatterns()
    {
        byte[] symbolData = [7];
        byte[] patternData = [8];
        SicProgram source = new(
            Header(),
            [new(SicOpcode.End, EndPayload.Instance)],
            Symbols: new Dictionary<ushort, SicSymbol>
            {
                [1] = new(1, 0, 0, 1, 1,
                    [new(SicOpcode.FillEllipse, new RawPayload(symbolData))])
            },
            Patterns: new Dictionary<ushort, SicPattern>
            {
                [2] = new(2, 1, 1,
                    [new(SicOpcode.FillNoise, new RawPayload(patternData))])
            });

        SicProgram normalized = new SicProgramNormalizer().Normalize(source);
        symbolData[0] = 70;
        patternData[0] = 80;

        RawPayload symbol = Assert.IsType<RawPayload>(normalized.SymbolTable[1].Instructions[0].Payload);
        RawPayload pattern = Assert.IsType<RawPayload>(normalized.PatternTable[2].Instructions[0].Payload);
        Assert.Equal((byte)7, symbol.Data[0]);
        Assert.Equal((byte)8, pattern.Data[0]);
        Assert.NotSame(source.SymbolTable, normalized.SymbolTable);
        Assert.NotSame(source.PatternTable, normalized.PatternTable);
    }

    private static SicProgram ProgramWith(params SicInstruction[] instructions) =>
        new(Header(), instructions);

    private static SicHeader Header() =>
        new(SicConstants.Magic, SicConstants.VersionMajor, SicConstants.VersionMinor,
            SicConstants.EndiannessLittle, SicConstants.HeaderSize, 4, 4, 0, 0);
}
