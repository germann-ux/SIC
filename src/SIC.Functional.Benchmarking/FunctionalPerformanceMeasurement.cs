using System.Diagnostics;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Core;
using SIC.Functional.Rendering;
using FunctionalRenderWorkCounter = SIC.Functional.Rendering.FunctionalRenderWorkCounter;

namespace SIC.Functional.Benchmarking;

public sealed record FunctionalPerformanceResult(double MegaPixelsPerSecond, long AllocatedBytes,
    TimeSpan Elapsed, ulong WorkUnits, string Stage);

public static class FunctionalPerformanceMeasurement
{
    public const double MinimumEvaluatorMegaPixelsPerSecond = 0.01;
    public const double MinimumRasterizerMegaPixelsPerSecond = 0.01;

    public static FunctionalPerformanceResult MeasureEvaluator(CompiledFunctionalExpression expression, int samples)
    {
        if (samples <= 0) throw new ArgumentOutOfRangeException(nameof(samples));
        var workspace=FunctionalEvaluator.CreateWorkspace(expression);
        long before=GC.GetAllocatedBytesForCurrentThread(); var watch=Stopwatch.StartNew(); ulong work=0;
        for(int i=0;i<samples;i++) { _=FunctionalEvaluator.EvaluateValue(expression,workspace,(i&255)+.5f,((i>>8)&255)+.5f); work=checked(work+(ulong)expression.NodeCount); }
        watch.Stop(); return Result("evaluator",samples,before,watch.Elapsed,work);
    }

    public static FunctionalPerformanceResult MeasureRasterizer(uint width,uint height,CompiledFunctionalExpression expression,FunctionalApplication application)
    {
        long before=GC.GetAllocatedBytesForCurrentThread(); var watch=Stopwatch.StartNew(); var counter=new FunctionalRenderWorkCounter();
        _=new FunctionalRasterizer().RasterizeMask(width,height,expression,application,FunctionalCoveragePolicy.BinaryPixelCenter,counter);
        watch.Stop(); return Result("rasterizer",checked((int)(width*height)),before,watch.Elapsed,counter.DynamicUnits);
    }

    private static FunctionalPerformanceResult Result(string stage,int samples,long before,TimeSpan elapsed,ulong work) =>
        new(elapsed.TotalSeconds==0?double.PositiveInfinity:samples/1_000_000d/elapsed.TotalSeconds,
            GC.GetAllocatedBytesForCurrentThread()-before,elapsed,work,stage);
}
