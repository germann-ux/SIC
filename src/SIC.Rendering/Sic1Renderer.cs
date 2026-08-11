using SIC.Contracts.Unified;
using SIC.Validation;

namespace SIC.Rendering;

public sealed record Sic1Raster(uint Width, uint Height, byte[] Rgba);

public static class Sic1Renderer
{
    private static readonly ushort[] SrgbToLinear = BuildSrgb();
    private static readonly byte[] LinearToSrgb = BuildLinear();
    public static Sic1Raster Render(ValidatedArtifact artifact)
    {
        var s = artifact.Scene;
        var pixels = new ushort[checked((int)(s.Width * s.Height * 4))];
        foreach (var a in s.Applications)
        {
            int x0 = Math.Clamp((int)Math.Floor(a.Bounds.X.ToDouble()), 0, (int)s.Width),
                y0 = Math.Clamp((int)Math.Floor(a.Bounds.Y.ToDouble()), 0, (int)s.Height),
                x1 = Math.Clamp((int)Math.Ceiling(a.Bounds.X.ToDouble() + a.Bounds.Width.ToDouble()), 0, (int)s.Width),
                y1 =
                    Math.Clamp((int)Math.Ceiling(a.Bounds.Y.ToDouble() + a.Bounds.Height.ToDouble()), 0, (int)s.Height);
            if (a.ClipApplication is uint clipIndex)
            {
                var clip = s.Applications[(int)clipIndex].Bounds;
                x0 = Math.Max(x0, Math.Clamp((int)Math.Floor(clip.X.ToDouble()), 0, (int)s.Width));
                y0 = Math.Max(y0, Math.Clamp((int)Math.Floor(clip.Y.ToDouble()), 0, (int)s.Height));
                x1 = Math.Min(
                    x1, Math.Clamp((int)Math.Ceiling(clip.X.ToDouble() + clip.Width.ToDouble()), 0, (int)s.Width));
                y1 = Math.Min(
                    y1, Math.Clamp((int)Math.Ceiling(clip.Y.ToDouble() + clip.Height.ToDouble()), 0, (int)s.Height));
            }
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    uint coverage = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            double px = x + (sx == 0 ? .25 : .75), py = y + (sy == 0 ? .25 : .75);
                            if (a.ClipApplication is uint clipApplication)
                            {
                                var clip = s.Applications[(int)clipApplication];
                                (double clipX, double clipY) = ToLocal(clip.Transform, px, py);
                                if (!Inside(s, clip.Geometry, clipX, clipY))
                                    continue;
                            }
                            (double localX, double localY) = ToLocal(a.Transform, px, py);
                            if (Inside(s, a.Geometry, localX, localY))
                                coverage += SampleFactor(s, a.Mask, localX, localY);
                        }
                    coverage = (coverage + 2) / 4;
                    if (coverage == 0)
                        continue;
                    (double paintX, double paintY) = ToLocal(a.Transform, x + .5, y + .5);
                    coverage = Mul(coverage, SampleFactor(s, a.Alpha, paintX, paintY));
                    var color = Paint(s, a.Paint, paintX, paintY);
                    Blend(pixels, ((y * (int)s.Width + x) * 4), color, (ushort)coverage);
                }
        }
        var output = new byte[pixels.Length];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            ushort alpha = pixels[i + 3];
            output[i + 3] = (byte)((alpha * 255u + 32767) / 65535);
            if (alpha == 0)
                continue;
            for (int c = 0; c < 3; c++)
            {
                uint straight = Math.Min(65535, (uint)pixels[i + c] * 65535 / alpha);
                output[i + c] = LinearToSrgb[straight];
            }
        }
        return new(s.Width, s.Height, output);
    }
    private static bool Inside(SicScene s, Source src, double x, double y)
    {
        if (src.Kind == SourceKind.Raster)
            return true;
        if (src.Kind == SourceKind.Traditional)
        {
            var r = s.Traditional[(int)src.Index];
            var q = r.Values.Select(v => v / 4294967296d).ToArray();
            return r.Kind switch { TraditionalKind.Rectangle =>
                                       x >= q[0] && x < q[0] + q[2] && y >= q[1] && y < q[1] + q[3],
                                   TraditionalKind.Circle =>
                                       (x - q[0]) * (x - q[0]) + (y - q[1]) * (y - q[1]) <= q[2] * q[2],
                                   TraditionalKind.RoundedRectangle => Box(x, y, q),
                                   _ => false };
        }
        if (src.Kind == SourceKind.Expression)
        {
            var e = s.Expressions[(int)src.Index];
            return EvalGeometry(e, x, y) <= 0;
        }
        return false;
    }
    private static bool Box(double x, double y,
                            double[] q) => x >= q[0] && y >= q[1] && x < q[0] + q[2] && y < q[1] + q[3];
    private static (double X, double Y) ToLocal(Affine transform, double x, double y)
    {
        double m11 = transform.M11.ToDouble(), m12 = transform.M12.ToDouble();
        double m21 = transform.M21.ToDouble(), m22 = transform.M22.ToDouble();
        double px = x - transform.Dx.ToDouble(), py = y - transform.Dy.ToDouble();
        double determinant = m11 * m22 - m12 * m21;
        return ((px * m22 - py * m21) / determinant, (py * m11 - px * m12) / determinant);
    }
    private static double EvalGeometry(SicExpression e, double x, double y)
    {
        var v = new double[e.Nodes.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var n = e.Nodes[i];
            double[] z = n.Immediates.Select(q => q / 4294967296d).ToArray();
            v[i] = n.Operation switch { SicOperation.CoordinateX => x,
                                        SicOperation.CoordinateY => y,
                                        SicOperation.Constant => z[0],
                                        SicOperation.Add => v[n.Inputs[0]] + v[n.Inputs[1]],
                                        SicOperation.Subtract => v[n.Inputs[0]] - v[n.Inputs[1]],
                                        SicOperation.Multiply => v[n.Inputs[0]] * v[n.Inputs[1]],
                                        SicOperation.Min => Math.Min(v[n.Inputs[0]], v[n.Inputs[1]]),
                                        SicOperation.Max => Math.Max(v[n.Inputs[0]], v[n.Inputs[1]]),
                                        SicOperation.Negate => -v[n.Inputs[0]],
                                        SicOperation.CircleSdf =>
                                            Math.Sqrt((x - z[0]) * (x - z[0]) + (y - z[1]) * (y - z[1])) - z[2],
                                        SicOperation.EllipseSdf => Ellipse(x - z[0], y - z[1], z[2], z[3]),
                                        SicOperation.BoxSdf =>
                                            Math.Max(Math.Abs(x - z[0]) - z[2], Math.Abs(y - z[1]) - z[3]),
                                        SicOperation.Union => Math.Min(v[n.Inputs[0]], v[n.Inputs[1]]),
                                        SicOperation.Intersection => Math.Max(v[n.Inputs[0]], v[n.Inputs[1]]),
                                        SicOperation.Difference => Math.Max(v[n.Inputs[0]], -v[n.Inputs[1]]),
                                        _ => 0 };
        }
        return v[e.RootNode];
    }
    // Fixed eight-step Newton projection; iteration count is part of SIC1 v1.
    private static double Ellipse(double x, double y, double rx, double ry)
    {
        x = Math.Abs(x);
        y = Math.Abs(y);
        if (x == 0 && y == 0)
            return -Math.Min(rx, ry);
        if (rx == ry)
            return Math.Sqrt(x * x + y * y) - rx;
        double t = Math.PI / 4;
        for (int i = 0; i < 8; i++)
        {
            double ct = Math.Cos(t), st = Math.Sin(t), ex = rx * ct, ey = ry * st, dx = ex - x, dy = ey - y;
            double f = dx * (-rx * st) + dy * (ry * ct);
            double fp = rx * rx * st * st + ry * ry * ct * ct + dx * (-rx * ct) + dy * (-ry * st);
            if (fp == 0)
                break;
            t = Math.Clamp(t - f / fp, 0, Math.PI / 2);
        }
        double px = rx * Math.Cos(t), py = ry * Math.Sin(t), d = Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
        return (x * x / (rx * rx) + y * y / (ry * ry) <= 1) ? -d : d;
    }
    private static LinearColor Paint(SicScene s, Source src, double x, double y)
    {
        if (src.Kind == SourceKind.Traditional)
            return s.Traditional[(int)src.Index].Color;
        if (src.Kind == SourceKind.Expression)
        {
            var n = s.Expressions[(int)src.Index].Nodes[(int)s.Expressions[(int)src.Index].RootNode];
            return new((ushort)n.Immediates[0], (ushort)n.Immediates[1], (ushort)n.Immediates[2],
                       (ushort)n.Immediates[3]);
        }
        if (src.Kind == SourceKind.Raster)
        {
            var r = s.Raster[(int)src.Index];
            int ix = Math.Clamp((int)x, 0, (int)r.Width - 1), iy = Math.Clamp((int)y, 0, (int)r.Height - 1),
                i = (iy * (int)r.Width + ix) * 4;
            return new(SrgbToLinear[r.Data[i]], SrgbToLinear[r.Data[i + 1]], SrgbToLinear[r.Data[i + 2]],
                       (ushort)(r.Data[i + 3] * 257));
        }
        return src.Literal;
    }
    private static ushort SampleFactor(SicScene s, Source src, double x, double y)
    {
        if (src.Kind == SourceKind.None)
            return 65535;
        if (src.Kind == SourceKind.Literal)
            return src.Literal.A;
        if (src.Kind == SourceKind.Expression)
        {
            var e = s.Expressions[(int)src.Index];
            var n = e.Nodes[(int)e.RootNode];
            return (ushort)n.Immediates[0];
        }
        if (src.Kind == SourceKind.Raster)
        {
            var r = s.Raster[(int)src.Index];
            int ix = Math.Clamp((int)x, 0, (int)r.Width - 1), iy = Math.Clamp((int)y, 0, (int)r.Height - 1),
                channels = r.Kind == RasterKind.Rgba8 ? 4 : 1, i = (iy * (int)r.Width + ix) * channels;
            return (ushort)(r.Data[i + (channels == 4 ? 3 : 0)] * 257);
        }
        return 65535;
    }
    private static void Blend(ushort[] p, int i, LinearColor c, ushort coverage)
    {
        uint sa = Mul(c.A, coverage), inv = 65535 - sa, da = p[i + 3];
        p[i] = (ushort)Math.Min(65535, Mul(c.R, sa) + Mul(p[i], inv));
        p[i + 1] = (ushort)Math.Min(65535, Mul(c.G, sa) + Mul(p[i + 1], inv));
        p[i + 2] = (ushort)Math.Min(65535, Mul(c.B, sa) + Mul(p[i + 2], inv));
        p[i + 3] = (ushort)Math.Min(65535, sa + Mul(da, inv));
    }
    private static uint Mul(uint a, uint b)
    {
        ulong v = (ulong)a * b;
        ulong q = v >> 16, r = v & 65535;
        return (uint)(q + (r > 32768 || (r == 32768 && (q & 1) != 0) ? 1UL : 0));
    }
    private static ushort[] BuildSrgb()
    {
        var t = new ushort[256];
        for (int i = 0; i < 256; i++)
        {
            double s = i / 255d, l = s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
            t[i] = (ushort)Math.Round(l * 65535, MidpointRounding.ToEven);
        }
        return t;
    }
    private static byte[] BuildLinear()
    {
        var t = new byte[65536];
        for (int i = 0; i < t.Length; i++)
        {
            double l = i / 65535d, s = l <= .0031308 ? 12.92 * l : 1.055 * Math.Pow(l, 1 / 2.4) - .055;
            t[i] = (byte)Math.Clamp((int)Math.Round(s * 255, MidpointRounding.ToEven), 0, 255);
        }
        return t;
    }
}
