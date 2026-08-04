using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Core;
using SIC.Rendering;

namespace SIC.Functional.Rendering;

public sealed class FunctionalRasterizer
{
    public SicImage RasterizeMask(uint canvasWidth, uint canvasHeight, CompiledFunctionalExpression expression,
        FunctionalApplication application, FunctionalCoveragePolicy coverage, FunctionalRenderWorkCounter counter)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(counter);
        if (expression.OutputType != FunctionalValueType.Scalar) throw new ArgumentException("Mask rasterization requires scalar output.", nameof(expression));
        if (application.Mode != FunctionalApplicationMode.FillMask) throw new ArgumentException("Mask rasterization requires FillMask application.", nameof(application));
        if (!Enum.IsDefined(coverage)) throw new ArgumentOutOfRangeException(nameof(coverage));

        var bounds = expression.EvaluationBounds;
        int left = Math.Max(0, bounds.X);
        int top = Math.Max(0, bounds.Y);
        int right = Math.Min(checked((int)canvasWidth), checked(bounds.X + bounds.Width));
        int bottom = Math.Min(checked((int)canvasHeight), checked(bounds.Y + bounds.Height));
        int samplesPerPixel = coverage == FunctionalCoveragePolicy.BinaryPixelCenter ? 1 : 4;
        ulong samples = (ulong)Math.Max(0, right - left) * (ulong)Math.Max(0, bottom - top) * (ulong)samplesPerPixel;
        ulong staticUnits = checked(samples * (ulong)expression.NodeCount);
        if (staticUnits > expression.MaximumRenderWork) throw new InvalidOperationException("The render exceeds its validated work limit.");
        ulong startingWork = counter.DynamicUnits;
        var workspace = FunctionalEvaluator.CreateWorkspace(expression);
        var image = new SicImage(canvasWidth, canvasHeight);
        ReadOnlySpan<float> offsets = coverage == FunctionalCoveragePolicy.BinaryPixelCenter
            ? [0.5f, 0.5f]
            : [0.25f, 0.25f, 0.75f, 0.25f, 0.25f, 0.75f, 0.75f, 0.75f];

        for (int y = top; y < bottom; y++)
        for (int x = left; x < right; x++)
        {
            int covered = 0;
            for (int sample = 0; sample < samplesPerPixel; sample++)
            {
                float value = FunctionalEvaluator.EvaluateValue(expression, workspace, x + offsets[sample * 2], y + offsets[sample * 2 + 1]);
                counter.Charge(expression.NodeCount); if (value <= 0f) covered++;
            }
            if (covered != 0) image.BlendPixel(x, y, WithCoverage(application.Color, covered, samplesPerPixel));
        }
        if (counter.DynamicUnits - startingWork > staticUnits) throw new InvalidOperationException("Dynamic work exceeded the static estimate.");
        return image;
    }

    public SicImage RasterizeCurve(uint canvasWidth, uint canvasHeight, CompiledFunctionalExpression expression,
        FunctionalApplication application, FunctionalCoveragePolicy coverage, int subdivisions, FunctionalRenderWorkCounter counter)
    {
        ArgumentNullException.ThrowIfNull(expression); ArgumentNullException.ThrowIfNull(application); ArgumentNullException.ThrowIfNull(counter);
        if (expression.OutputType != FunctionalValueType.Vec2) throw new ArgumentException("Curve rasterization requires Vec2 output.", nameof(expression));
        if (application.Mode != FunctionalApplicationMode.StrokeCurve) throw new ArgumentException("Curve rasterization requires StrokeCurve application.", nameof(application));
        if (!Enum.IsDefined(coverage)) throw new ArgumentOutOfRangeException(nameof(coverage));
        if (subdivisions is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(subdivisions));
        var bounds = expression.EvaluationBounds;
        int samples = coverage == FunctionalCoveragePolicy.BinaryPixelCenter ? 1 : 4;
        int canvasWidthInt=checked((int)canvasWidth), canvasHeightInt=checked((int)canvasHeight);
        int clippedWidth=Math.Max(0,Math.Min(canvasWidthInt,checked(bounds.X+bounds.Width))-Math.Max(0,bounds.X));
        int clippedHeight=Math.Max(0,Math.Min(canvasHeightInt,checked(bounds.Y+bounds.Height))-Math.Max(0,bounds.Y));
        ulong curveWork=checked((ulong)expression.NodeCount*(ulong)(subdivisions+1)+(ulong)clippedWidth*(ulong)clippedHeight*(ulong)samples*(ulong)subdivisions);
        if(curveWork>expression.MaximumRenderWork) throw new InvalidOperationException("Curve render exceeds its validated work limit.");
        ulong startingWork=counter.DynamicUnits;
        var workspace=FunctionalEvaluator.CreateWorkspace(expression);
        var points = new (float X, float Y)[subdivisions + 1];
        for (int i = 0; i <= subdivisions; i++) { var p = FunctionalEvaluator.EvaluateVec2(expression,workspace,(float)i / subdivisions); points[i] = (p.X, p.Y); counter.Charge(expression.NodeCount); }
        var image = new SicImage(canvasWidth, canvasHeight);
        ReadOnlySpan<float> offsets = samples == 1 ? [0.5f,0.5f] : [0.25f,0.25f, .75f,.25f, .25f,.75f, .75f,.75f];
        for (int y=Math.Max(0,bounds.Y); y<Math.Min((int)canvasHeight,bounds.Y+bounds.Height); y++)
        for (int x=Math.Max(0,bounds.X); x<Math.Min((int)canvasWidth,bounds.X+bounds.Width); x++)
        {
            int covered=0;
            for(int s=0;s<samples;s++) { counter.Charge(subdivisions); if (DistanceToPolyline(x+offsets[s*2],y+offsets[s*2+1],points) <= application.StrokeWidth/2f) covered++; }
            if(covered>0) image.BlendPixel(x,y,WithCoverage(application.Color,covered,samples));
        }
        if(counter.DynamicUnits-startingWork>curveWork) throw new InvalidOperationException("Dynamic curve work exceeded its static estimate.");
        return image;
    }

    private static SIC.Contracts.Models.SicColor WithCoverage(SIC.Contracts.Models.SicColor color, int covered, int samples) =>
        color with { Alpha = (byte)((color.Alpha * covered + samples / 2) / samples) };

    private static float DistanceToPolyline(float x,float y,(float X,float Y)[] points)
    {
        float best=float.PositiveInfinity;
        for(int i=1;i<points.Length;i++) { float ax=points[i-1].X,ay=points[i-1].Y,bx=points[i].X,by=points[i].Y,dx=bx-ax,dy=by-ay; float d=dx*dx+dy*dy; float t=d==0?0:Math.Clamp(((x-ax)*dx+(y-ay)*dy)/d,0,1); best=Math.Min(best,MathF.Sqrt(MathF.Pow(x-(ax+dx*t),2)+MathF.Pow(y-(ay+dy*t),2))); }
        return best;
    }
}
