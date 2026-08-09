using System.Collections.Immutable;
using System.Buffers.Binary;
using System.Security.Cryptography;
using SIC.Compiler;
using SIC.Contracts.Unified;
using SIC.Format;
using SIC.Runtime;
using SIC.Selection;

namespace SIC.Integration.Tests;

public sealed class Sic1UnifiedPipelineTests
{
    [Fact]
    public void Hybrid_scene_round_trips_validates_and_executes()
    {
        byte[] source = new byte[4 * 4 * 4];
        var red = new LinearColor(65535, 0, 0, 65535);
        var rect =
            new TraditionalResource(TraditionalKind.Rectangle, [0, 0, Q32.FromInt(4).Raw, Q32.FromInt(4).Raw], red);
        var circle = new SicExpression(
            SicValueType.Geometry, [ExpressionNode.Create(SicOperation.CircleSdf, SicValueType.Geometry, null,
                                                          Q32.FromInt(2).Raw, Q32.FromInt(2).Raw, Q32.FromInt(1).Raw)],
            0);
        var raster = new RasterResource(RasterKind.Rgba8, 1, 1, [0, 0, 255, 255]);
        var apps = ImmutableArray.Create(App(new(SourceKind.Traditional, SicValueType.Geometry, 0, default),
                                             new(SourceKind.Traditional, SicValueType.Color, 0, default)),
                                         App(new(SourceKind.Expression, SicValueType.Geometry, 0, default),
                                             new(SourceKind.Raster, SicValueType.Color, 0, default)));
        var temporary = SicScene.Create(4, 4, apps, FidelityPolicy.Exact(new byte[32]), [rect], [raster], [circle]);
        byte[] first = Sic1Codec.Serialize(temporary);
        var rendered = Sic1ExecutionPipeline.Execute(first).Raster.Rgba;
        var scene = temporary with { Fidelity = FidelityPolicy.Exact(SHA256.HashData(rendered)) };
        byte[] bytes = Sic1Codec.Serialize(scene);
        Assert.Equal(bytes, Sic1Codec.Serialize(Sic1Codec.Parse(bytes)));
        var evaluation = UnifiedCandidatePipeline.Evaluate(new("hybrid", "1", scene), rendered);
        Assert.True(evaluation.Admissible);
        Assert.Equal(RepresentationFamily.Hybrid, evaluation.Artifact!.Families);
        Assert.Same(evaluation.Artifact, UnifiedCandidateSelector.Select([evaluation], true));
    }

    [Fact]
    public void Corruption_and_false_exact_declaration_are_rejected()
    {
        var red = new LinearColor(65535, 0, 0, 65535);
        var rect =
            new TraditionalResource(TraditionalKind.Rectangle, [0, 0, Q32.FromInt(1).Raw, Q32.FromInt(1).Raw], red);
        var scene = SicScene.Create(1, 1, [App(new(SourceKind.Traditional, SicValueType.Geometry, 0, default),
                                               new(SourceKind.Traditional, SicValueType.Color, 0, default))],
                                    FidelityPolicy.Exact(new byte[32]), [rect]);
        byte[] bytes = Sic1Codec.Serialize(scene);
        bytes[56] ^= 1;
        Assert.Throws<SicFormatException>(() => Sic1Codec.Parse(bytes));
        Assert.False(UnifiedCandidatePipeline.Evaluate(new("traditional", "1", scene), new byte[4]).Admissible);
    }

    [Fact]
    public void Parser_rejects_reserved_fields_and_nonzero_padding()
    {
        var scene = SolidScene();
        byte[] reserved = Sic1Codec.Serialize(scene);
        reserved[60] = 1;
        Assert.Throws<SicFormatException>(() => Sic1Codec.Parse(reserved));

        var raster = new RasterResource(RasterKind.Rgba8, 1, 1, [0, 0, 0, 0]);
        byte[] padding = Sic1Codec.Serialize(scene with { Raster = [raster] });
        ulong offset = BinaryPrimitives.ReadUInt64LittleEndian(padding.AsSpan(104));
        ulong length = BinaryPrimitives.ReadUInt64LittleEndian(padding.AsSpan(112));
        int paddingIndex = checked((int)(offset + length));
        Assert.True(paddingIndex < padding.Length);
        padding[paddingIndex] = 1;
        Assert.Throws<SicFormatException>(() => Sic1Codec.Parse(padding));
    }

    [Fact]
    public void Validator_rejects_non_topological_and_degenerate_expressions()
    {
        var invalidExpression = new SicExpression(
            SicValueType.Geometry, [ExpressionNode.Create(SicOperation.Union, SicValueType.Geometry, [0u, 0u])], 0);
        var scene = SolidScene() with { Expressions = [invalidExpression] };
        byte[] bytes = Sic1Codec.Serialize(scene);
        Assert.Throws<SIC.Validation.Sic1ValidationException>(() =>
                                                                  SIC.Validation.Sic1Validator.Validate(scene, bytes));
    }

    private static SicScene SolidScene()
    {
        var red = new LinearColor(65535, 0, 0, 65535);
        var rect =
            new TraditionalResource(TraditionalKind.Rectangle, [0, 0, Q32.FromInt(1).Raw, Q32.FromInt(1).Raw], red);
        return SicScene.Create(1, 1, [App(new(SourceKind.Traditional, SicValueType.Geometry, 0, default),
                                          new(SourceKind.Traditional, SicValueType.Color, 0, default))],
                               FidelityPolicy.Exact(new byte[32]), [rect]);
    }
    private static Application App(Source geometry,
                                   Source paint) => new(new(default, default, Q32.FromInt(4), Q32.FromInt(4)),
                                                        Affine.Identity, geometry, paint,
                                                        Source.None(SicValueType.Alpha),
                                                        Source.None(SicValueType.Mask));
}
