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
        var evaluation =
            UnifiedCandidatePipeline.Evaluate(new("hybrid", "1", scene), CanonicalRgba.Create(4, 4, rendered));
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
        Assert.False(
            UnifiedCandidatePipeline.Evaluate(new("traditional", "1", scene), CanonicalRgba.Create(1, 1, new byte[4]))
                .Admissible);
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
            SicValueType.Scalar, [ExpressionNode.Create(SicOperation.Add, SicValueType.Scalar)], 0);
        var scene = SolidScene() with { Expressions = [invalidExpression] };
        byte[] bytes = Sic1Codec.Serialize(scene);
        Assert.Throws<SIC.Validation.Sic1ValidationException>(() =>
                                                                  SIC.Validation.Sic1Validator.Validate(scene, bytes));
    }

    [Fact]
    public void Literal_color_survives_round_trip()
    {
        var scene =
            SicScene.Create(1, 1, [new(new(default, default, Q32.FromInt(1), Q32.FromInt(1)), Affine.Identity,
                                       new(SourceKind.Traditional, SicValueType.Geometry, 0, default),
                                       Source.LiteralColor(new(65535, 0, 0, 65535)), Source.None(SicValueType.Alpha),
                                       Source.None(SicValueType.Mask))],
                            FidelityPolicy.Exact(new byte[32]),
                            [new(TraditionalKind.Rectangle, [0, 0, Q32.FromInt(1).Raw, Q32.FromInt(1).Raw], default)]);

        byte[] bytes = Sic1Codec.Serialize(scene);
        var parsed = Sic1Codec.Parse(bytes);

        Assert.Equal(new LinearColor(65535, 0, 0, 65535), parsed.Applications[0].Paint.Literal);
        Assert.Equal(bytes, Sic1Codec.Serialize(parsed));
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, Sic1ExecutionPipeline.Execute(bytes).Raster.Rgba);
    }

    [Fact]
    public void Transform_clip_mask_and_alpha_affect_coverage()
    {
        var geometry = new TraditionalResource(TraditionalKind.Rectangle,
                                               [0, 0, Q32.FromInt(1).Raw, Q32.FromInt(1).Raw], new(65535, 0, 0, 65535));
        var halfMask = new SicExpression(
            SicValueType.Mask, [ExpressionNode.Create(SicOperation.Constant, SicValueType.Mask, null, 32768)], 0);
        var halfAlpha = new SicExpression(
            SicValueType.Alpha, [ExpressionNode.Create(SicOperation.Constant, SicValueType.Alpha, null, 32768)], 0);
        var translated = new Affine(Q32.FromInt(1), default, default, Q32.FromInt(1), Q32.FromInt(1), default);
        var clip = new Application(new(Q32.FromInt(1), default, Q32.FromInt(1), Q32.FromInt(1)), translated,
                                   new(SourceKind.Traditional, SicValueType.Geometry, 0, default),
                                   Source.LiteralColor(default), Source.None(SicValueType.Alpha),
                                   Source.None(SicValueType.Mask));
        var painted =
            clip with { Paint = new(SourceKind.Traditional, SicValueType.Color, 0, default),
                        Alpha = new(SourceKind.Expression, SicValueType.Alpha, 1, default),
                        Mask = new(SourceKind.Expression, SicValueType.Mask, 0, default), ClipApplication = 0 };
        var scene = SicScene.Create(2, 1, [clip, painted], FidelityPolicy.Exact(new byte[32]), [geometry],
                                    expressions: [halfMask, halfAlpha]);

        var raster = Sic1ExecutionPipeline.Execute(Sic1Codec.Serialize(scene)).Raster.Rgba;

        Assert.Equal(0, raster[3]);
        Assert.InRange(raster[7], (byte)63, (byte)65);
    }

    [Fact]
    public void Ellipse_center_is_inside()
    {
        var ellipse = new SicExpression(
            SicValueType.Geometry,
            [ExpressionNode.Create(SicOperation.EllipseSdf, SicValueType.Geometry, null, new Q32(1L << 30).Raw,
                                   new Q32(1L << 30).Raw, new Q32(1L << 29).Raw, new Q32(1L << 29).Raw)],
            0);
        var scene = SicScene.Create(1, 1, [App(new(SourceKind.Expression, SicValueType.Geometry, 0, default),
                                               Source.LiteralColor(new(65535, 65535, 65535, 65535)))],
                                    FidelityPolicy.Exact(new byte[32]), expressions: [ellipse]);

        Assert.Contains((byte)255, Sic1ExecutionPipeline.Execute(Sic1Codec.Serialize(scene)).Raster.Rgba);
    }

    [Fact]
    public void Parser_rejects_unsupported_application_semantics()
    {
        byte[] bytes = Sic1Codec.Serialize(SolidScene());
        int directory = FindChunk(bytes, "APPL");
        int payload = checked((int)BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(directory + 8)));
        bytes[payload + 124] = 2;
        RewriteChunkCrc(bytes, directory);

        Assert.Throws<SicFormatException>(() => Sic1Codec.Parse(bytes));
    }

    [Fact]
    public void Candidate_checks_dimensions_and_only_reports_referenced_families()
    {
        var scene = SolidScene() with { Width = 2, Height = 2, Raster = [new(RasterKind.Rgba8, 1, 1, [0, 0, 0, 0])] };
        byte[] rendered = Sic1ExecutionPipeline.Execute(Sic1Codec.Serialize(scene)).Raster.Rgba;
        scene = scene with { Fidelity = FidelityPolicy.Exact(SHA256.HashData(rendered)) };

        var wrongDimensions =
            UnifiedCandidatePipeline.Evaluate(new("traditional", "1", scene), CanonicalRgba.Create(1, 4, rendered));
        var valid =
            UnifiedCandidatePipeline.Evaluate(new("traditional", "1", scene), CanonicalRgba.Create(2, 2, rendered));

        Assert.Equal("Fidelity.Dimension", wrongDimensions.Rejection!.Reason);
        Assert.Equal(RepresentationFamily.Traditional, valid.Artifact!.Families);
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

    private static int FindChunk(byte[] bytes, string type)
    {
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(20));
        for (int i = 0; i < count; i++)
        {
            int offset = 32 + i * 32;
            if (System.Text.Encoding.ASCII.GetString(bytes, offset, 4) == type)
                return offset;
        }
        throw new InvalidOperationException($"Chunk {type} not found.");
    }

    private static void RewriteChunkCrc(byte[] bytes, int directory)
    {
        int offset = checked((int)BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(directory + 8)));
        int length = checked((int)BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(directory + 16)));
        uint crc = 0xffffffff;
        foreach (byte value in bytes.AsSpan(offset, length))
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ (0x82f63b78u & (uint) - (int)(crc & 1));
        }
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(directory + 24), ~crc);
    }
}
