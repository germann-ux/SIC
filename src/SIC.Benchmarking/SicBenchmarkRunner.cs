using System.Diagnostics;
using SIC.Compiler;
using SIC.Runtime;

namespace SIC.Benchmarking;

public sealed record SicBenchmarkResult(
    string CaseName, int PngBytes, int? WebPBytes, int? SicBytes,
    double CompileMilliseconds, double RenderMilliseconds, int InstructionCount,
    bool Accepted, string Reason);

public sealed class SicBenchmarkRunner
{
    public SicBenchmarkResult Run(string caseName, byte[] png, byte[]? webP = null, int renderRepetitions = 10)
    {
        if (renderRepetitions <= 0) throw new ArgumentOutOfRangeException(nameof(renderRepetitions));
        Stopwatch timer = Stopwatch.StartNew();
        SicCompilationResult compilation = new SicPngCompiler().Compile(png, requireSmallerThanSource: false);
        timer.Stop(); double compileMs = timer.Elapsed.TotalMilliseconds;
        double renderMs = 0;
        if (compilation.SerializedBytes is not null)
        {
            SicExecutionPipeline pipeline = new(); timer.Restart();
            for (int i = 0; i < renderRepetitions; i++) pipeline.LoadValidateExecuteRender(compilation.SerializedBytes);
            timer.Stop(); renderMs = timer.Elapsed.TotalMilliseconds / renderRepetitions;
        }
        return new(caseName, png.Length, webP?.Length, compilation.SerializedBytes?.Length, compileMs, renderMs,
            compilation.InstructionCount, compilation.Accepted, compilation.Reason);
    }
}
