using System.Collections.Immutable;
using System.Numerics;
using System.Security.Cryptography;
using SIC.Contracts.Unified;

namespace SIC.Validation;

public sealed record Sic1Diagnostic(string Code, string Message, int Record = -1);
public sealed record ValidatedArtifact(SicScene Scene, ImmutableArray<byte> Sha256, ulong ValidationWork,
                                       ulong ExecutionWork, ulong PeakMemoryBound);

public static class Sic1Validator
{
    public static ValidatedArtifact Validate(SicScene s, ReadOnlySpan<byte> artifactBytes)
    {
        if (s.Width is 0 or > 65535 || s.Height is 0 or > 65535 || (ulong)s.Width * s.Height > Sic1Limits.MaxPixels)
            Fail("Semantic.Canvas");
        if (s.Applications.Length is 0 || s.Applications.Length > Sic1Limits.MaxApplications)
            Fail("Budget.Applications");
        if (s.Traditional.Length + s.Raster.Length > 65_535)
            Fail("Budget.Resources");
        if (s.Expressions.Length > 16_384)
            Fail("Budget.Expressions");
        foreach (var raster in s.Raster)
        {
            int channels = raster.Kind == RasterKind.Rgba8 ? 4 : raster.Kind == RasterKind.Mask8 ? 1 : 0;
            if (channels == 0 || raster.Width is 0 or > 65535 || raster.Height is 0 or > 65535 ||
                raster.Data.Length != checked((long)raster.Width * raster.Height * channels))
                Fail("Semantic.Raster");
        }
        foreach (var resource in s.Traditional)
            ValidateTraditional(resource);
        ulong nodes = 0, work = 0;
        for (int ei = 0; ei < s.Expressions.Length; ei++)
        {
            var e = s.Expressions[ei];
            nodes += (uint)e.Nodes.Length;
            if (e.Nodes.Length == 0 || e.RootNode >= e.Nodes.Length)
                Fail("Semantic.Root");
            var depth = new int[e.Nodes.Length];
            var reachable = new bool[e.Nodes.Length];
            for (int i = 0; i < e.Nodes.Length; i++)
            {
                var n = e.Nodes[i];
                ValidateNode(n, e.Nodes, i);
                int d = 1;
                foreach (uint input in n.Inputs)
                {
                    if (input >= (uint)i)
                        Fail("Semantic.Cycle");
                    d = Math.Max(d, checked(depth[input] + 1));
                }
                depth[i] = d;
                if (d > Sic1Limits.MaxDepth)
                    Fail("Budget.Depth");
                work = checked(work + Cost(n.Operation));
            }
            var stack = new Stack<uint>();
            stack.Push(e.RootNode);
            while (stack.Count > 0)
            {
                uint i = stack.Pop();
                if (reachable[i])
                    continue;
                reachable[i] = true;
                foreach (uint x in e.Nodes[(int)i].Inputs)
                    stack.Push(x);
            }
            if (reachable.Any(x => !x))
                Fail("Semantic.NonCanonical.Unreachable");
            if (e.Nodes[(int)e.RootNode].OutputType != e.OutputType)
                Fail("Semantic.Type");
        }
        if (nodes > Sic1Limits.MaxNodes)
            Fail("Budget.Nodes");
        for (int i = 0; i < s.Applications.Length; i++)
        {
            var a = s.Applications[i];
            if (a.Bounds.Width.Raw <= 0 || a.Bounds.Height.Raw <= 0)
                Fail("Semantic.Bounds");
            if ((BigInteger)a.Transform.M11.Raw * a.Transform.M22.Raw ==
                (BigInteger)a.Transform.M12.Raw * a.Transform.M21.Raw)
                Fail("Semantic.Transform");
            if (a.ClipApplication is uint c && c >= i)
                Fail("Semantic.Reference.Clip");
            if (a.Subdivisions is 0 or > 4096)
                Fail("Budget.CurveSubdivisions");
            Check(a.Geometry, SicValueType.Geometry, s, i);
            Check(a.Paint, SicValueType.Color, s, i);
            Check(a.Alpha, SicValueType.Alpha, s, i, true);
            Check(a.Mask, SicValueType.Mask, s, i, true);
        }
        ulong imageWork = checked((ulong)s.Width * s.Height * 4 * (work + 4 * (ulong)s.Applications.Length));
        if (imageWork > Sic1Limits.MaxWork)
            Fail("Budget.ImageWork");
        ulong rasterBytes = 0;
        foreach (var raster in s.Raster)
            rasterBytes = checked(rasterBytes + (uint)raster.Data.Length);
        ulong memory = checked((ulong)s.Width * s.Height * 8 + rasterBytes);
        if (memory > 1UL << 30)
            Fail("Budget.Memory");
        if (s.Fidelity.SourceSha256.Length != 32)
            Fail("Semantic.FidelityHash");
        if (s.Fidelity.Mode == FidelityMode.Exact &&
            (s.Fidelity.MaxChannelError != 0 || s.Fidelity.MaxDifferingPixels != 0 || s.Fidelity.MaxSquaredError != 0))
            Fail("Semantic.FidelityExact");
        if (s.Fidelity.Mode == FidelityMode.BoundedLossy && s.Fidelity.MaxChannelError == 0 &&
            s.Fidelity.MaxDifferingPixels == 0 && s.Fidelity.MaxSquaredError == 0)
            Fail("Semantic.FidelityBoundedLossy");
        if (s.Fidelity.Mode is not (FidelityMode.Exact or FidelityMode.BoundedLossy))
            Fail("Semantic.FidelityMode");
        return new(s, SHA256.HashData(artifactBytes).ToImmutableArray(), nodes + s.Applications.Length, imageWork,
                   memory);
    }
    private static void Check(Source x, SicValueType expected, SicScene s, int record, bool optional = false)
    {
        if (x.Kind == SourceKind.None)
        {
            if (!optional)
                Fail("Semantic.Source.Required");
            if (x.Index != uint.MaxValue)
                Fail("Semantic.Source.NonCanonical");
            return;
        }
        if (x.Type != expected)
            Fail("Semantic.Source.Type");
        int count = x.Kind switch { SourceKind.Traditional => s.Traditional.Length,
                                    SourceKind.Expression => s.Expressions.Length, SourceKind.Raster => s.Raster.Length,
                                    SourceKind.Literal => int.MaxValue,
                                    _ => 0 };
        if (x.Index >= count)
            Fail("Semantic.Source.Reference");
        if (x.Kind == SourceKind.Expression && s.Expressions[(int)x.Index].OutputType != expected)
            Fail("Semantic.Source.Output");
        if (x.Kind == SourceKind.Literal && expected != SicValueType.Color)
            Fail("Semantic.Source.LiteralType");
        if (x.Kind == SourceKind.Raster)
        {
            var kind = s.Raster[(int)x.Index].Kind;
            if (expected == SicValueType.Color && kind != RasterKind.Rgba8 ||
                expected == SicValueType.Mask && kind != RasterKind.Mask8 ||
                expected is not (SicValueType.Color or SicValueType.Mask))
                Fail("Semantic.Source.RasterType");
        }
        if (x.Kind == SourceKind.Traditional && expected is not (SicValueType.Geometry or SicValueType.Color))
            Fail("Semantic.Source.TraditionalType");
    }
    private static uint Cost(SicOperation op) => op is SicOperation.Length or SicOperation.EllipseSdf ? 8u
                                                 : op is SicOperation.Solid or SicOperation.Mix       ? 2u
                                                                                                      : 1u;
    private static void ValidateTraditional(TraditionalResource r)
    {
        int expected = r.Kind switch { TraditionalKind.Rectangle => 4, TraditionalKind.RoundedRectangle => 5,
                                       TraditionalKind.Circle => 3, TraditionalKind.LinearGradient => 8,
                                       _ => -1 };
        if (expected < 0 || r.Values.Length != expected)
            Fail("Semantic.Traditional");
        if (r.Kind == TraditionalKind.Circle && r.Values[2] <= 0)
            Fail("Semantic.Degenerate");
        if (r.Kind is TraditionalKind.Rectangle or TraditionalKind.RoundedRectangle &&
            (r.Values[2] <= 0 || r.Values[3] <= 0))
            Fail("Semantic.Degenerate");
        if (r.Kind == TraditionalKind.RoundedRectangle && r.Values[4] <= 0)
            Fail("Semantic.Degenerate");
        if (r.Kind == TraditionalKind.LinearGradient && r.Values[4] == r.Values[6] && r.Values[5] == r.Values[7])
            Fail("Semantic.Degenerate");
    }
    private static void ValidateNode(ExpressionNode n, ImmutableArray<ExpressionNode> nodes, int index)
    {
        (int arity, int immediate, SicValueType type) =
            n.Operation switch { SicOperation.Constant => (0, 1, n.OutputType),
                                 SicOperation.CoordinateX or SicOperation.CoordinateY => (0, 0, SicValueType.Scalar),
                                 SicOperation.Add or SicOperation.Subtract or SicOperation.Multiply or
                                     SicOperation.Min or SicOperation.Max => (2, 0, SicValueType.Scalar),
                                 SicOperation.Abs or SicOperation.Negate => (1, 0, SicValueType.Scalar),
                                 SicOperation.CircleSdf => (0, 3, SicValueType.Geometry),
                                 SicOperation.EllipseSdf => (0, 4, SicValueType.Geometry),
                                 SicOperation.BoxSdf => (0, 4, SicValueType.Geometry),
                                 SicOperation.Union or SicOperation.Intersection or SicOperation.Difference =>
                                     (2, 0, SicValueType.Geometry),
                                 SicOperation.Solid => (0, 4, SicValueType.Color),
                                 _ => (-1, -1, n.OutputType) };
        if (arity < 0 || n.Inputs.Length != arity || n.Immediates.Length != immediate || n.OutputType != type)
            Fail("Semantic.OperationSignature");
        foreach (uint input in n.Inputs)
            if (input >= index || nodes[(int)input].OutputType != InputType(n.Operation))
                Fail("Semantic.OperationType");
        if (n.Operation == SicOperation.CircleSdf && n.Immediates[2] <= 0 ||
            n.Operation == SicOperation.EllipseSdf && (n.Immediates[2] <= 0 || n.Immediates[3] <= 0) ||
            n.Operation == SicOperation.BoxSdf && (n.Immediates[2] <= 0 || n.Immediates[3] <= 0))
            Fail("Semantic.Degenerate");
        if ((n.OutputType is SicValueType.Alpha or SicValueType.Mask) && n.Operation == SicOperation.Constant &&
            n.Immediates[0] is < 0 or > 65535)
            Fail("Semantic.ColorDomain");
        if (n.Operation == SicOperation.Solid && n.Immediates.Any(v => v is < 0 or > 65535))
            Fail("Semantic.ColorDomain");
    }
    private static SicValueType InputType(SicOperation op) =>
        op is SicOperation.Union or SicOperation.Intersection or SicOperation.Difference ? SicValueType.Geometry
                                                                                         : SicValueType.Scalar;
    private static void Fail(string code) => throw new Sic1ValidationException(code);
}
public sealed class Sic1ValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
