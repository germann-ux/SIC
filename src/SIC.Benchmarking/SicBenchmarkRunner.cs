using System.Diagnostics;
using System.Security.Cryptography;
using SIC.Compiler;
using SIC.Rendering;
using SIC.Runtime;

namespace SIC.Benchmarking;

public sealed record SicTimingStatistics(
    int Samples,
    double MinimumMilliseconds,
    double MedianMilliseconds,
    double MeanMilliseconds,
    double P95Milliseconds,
    double MaximumMilliseconds,
    double StandardDeviationMilliseconds);

public sealed record SicFidelityMetrics(
    bool ExactPixelMatch,
    long DifferentPixels,
    double DifferentPixelRatio,
    double MeanAbsoluteChannelError,
    byte MaximumChannelError);

public sealed record SicBenchmarkResult(
    string CaseName,
    int Width,
    int Height,
    int PngBytes,
    int? WebPBytes,
    int? SicBytes,
    double? SicToPngRatio,
    double? SicToWebPRatio,
    int InstructionCount,
    string Strategy,
    IReadOnlyList<SicCompilationCandidate> Candidates,
    SicTimingStatistics CompileTime,
    SicTimingStatistics RenderTime,
    long CompileAllocatedBytesMean,
    long RenderAllocatedBytesMean,
    double RenderMegapixelsPerSecond,
    SicFidelityMetrics Fidelity,
    string PngSha256,
    string? WebPSha256,
    string? SicSha256,
    bool Accepted,
    string Reason);

public sealed class SicBenchmarkRunner
{
    public SicBenchmarkResult Run(
        string caseName,
        byte[] png,
        byte[]? webP = null,
        int compileRepetitions = 10,
        int renderRepetitions = 30,
        int warmupRepetitions = 3)
    {
        if (compileRepetitions <= 0) throw new ArgumentOutOfRangeException(nameof(compileRepetitions));
        if (renderRepetitions <= 0) throw new ArgumentOutOfRangeException(nameof(renderRepetitions));
        if (warmupRepetitions < 0) throw new ArgumentOutOfRangeException(nameof(warmupRepetitions));

        SicPngCompiler compiler = new();
        for (int i = 0; i < warmupRepetitions; i++) compiler.Compile(png, requireSmallerThanSource: false);

        double[] compileSamples = new double[compileRepetitions];
        long compileAllocated = 0;
        SicCompilationResult compilation = null!;
        for (int i = 0; i < compileRepetitions; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            compilation = compiler.Compile(png, requireSmallerThanSource: false);
            compileSamples[i] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            compileAllocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        SicImage source = new SicPngDecoder().Decode(png);
        double[] renderSamples = new double[renderRepetitions];
        long renderAllocated = 0;
        SicImage? rendered = null;
        if (compilation.SerializedBytes is not null)
        {
            SicExecutionPipeline pipeline = new();
            for (int i = 0; i < warmupRepetitions; i++) pipeline.LoadValidateExecuteRender(compilation.SerializedBytes);
            for (int i = 0; i < renderRepetitions; i++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                long started = Stopwatch.GetTimestamp();
                rendered = pipeline.LoadValidateExecuteRender(compilation.SerializedBytes);
                renderSamples[i] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                renderAllocated += GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        SicTimingStatistics compileStatistics = Statistics(compileSamples);
        SicTimingStatistics renderStatistics = Statistics(renderSamples);
        SicFidelityMetrics fidelity = rendered is null ? UnavailableFidelity() : Compare(source, rendered);
        int? sicBytes = compilation.SerializedBytes?.Length;
        double megapixels = ((double)source.Width * source.Height) / 1_000_000d;
        double throughput = renderStatistics.MeanMilliseconds <= 0 ? 0 : megapixels / (renderStatistics.MeanMilliseconds / 1000d);

        return new SicBenchmarkResult(
            caseName, (int)source.Width, (int)source.Height, png.Length, webP?.Length, sicBytes,
            sicBytes is null ? null : (double)sicBytes / png.Length,
            sicBytes is null || webP is null ? null : (double)sicBytes / webP.Length,
            compilation.InstructionCount, compilation.Strategy, compilation.Candidates, compileStatistics, renderStatistics,
            compileAllocated / compileRepetitions, renderAllocated / renderRepetitions, throughput, fidelity,
            Hash(png), webP is null ? null : Hash(webP), compilation.SerializedBytes is null ? null : Hash(compilation.SerializedBytes),
            compilation.Accepted, compilation.Reason);
    }

    private static SicTimingStatistics Statistics(double[] values)
    {
        double[] sorted = values.Order().ToArray();
        double mean = values.Average();
        double variance = values.Select(value => (value - mean) * (value - mean)).Average();
        return new(values.Length, sorted[0], Percentile(sorted, 0.50), mean, Percentile(sorted, 0.95), sorted[^1], Math.Sqrt(variance));
    }

    private static double Percentile(double[] sorted, double percentile)
    {
        double position = (sorted.Length - 1) * percentile;
        int lower = (int)Math.Floor(position); int upper = (int)Math.Ceiling(position);
        return lower == upper ? sorted[lower] : sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower));
    }

    private static SicFidelityMetrics Compare(SicImage expected, SicImage actual)
    {
        if (expected.Width != actual.Width || expected.Height != actual.Height)
            return new(false, (long)expected.Width * expected.Height, 1, 255, 255);
        ReadOnlySpan<byte> left = expected.Pixels; ReadOnlySpan<byte> right = actual.Pixels;
        long differentPixels = 0, absoluteError = 0; byte maximumError = 0;
        for (int offset = 0; offset < left.Length; offset += 4)
        {
            bool different = false;
            for (int channel = 0; channel < 4; channel++)
            {
                byte error = (byte)Math.Abs(left[offset + channel] - right[offset + channel]);
                absoluteError += error; maximumError = Math.Max(maximumError, error); different |= error != 0;
            }
            if (different) differentPixels++;
        }
        long pixels = (long)expected.Width * expected.Height;
        return new(differentPixels == 0, differentPixels, (double)differentPixels / pixels,
            (double)absoluteError / (pixels * 4), maximumError);
    }

    private static SicFidelityMetrics UnavailableFidelity() => new(false, 0, 0, 0, 0);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
