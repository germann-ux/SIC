using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SIC.Compiler;
using SIC.Functional.Benchmarking;
using SIC.Functional.Contracts.Profiles;
using SIC.Rendering;

return await FunctionalBenchmarkCli.RunAsync(args);

internal static class FunctionalBenchmarkCli
{
    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            if (args.Contains("--help", StringComparer.OrdinalIgnoreCase) || args.Length == 0)
            {
                Console.WriteLine(Usage);
                return args.Length == 0 ? 1 : 0;
            }

            BenchmarkOptions options = BenchmarkOptions.Parse(args);
            Directory.CreateDirectory(options.OutputPath);
            Directory.CreateDirectory(Path.Combine(options.OutputPath, "artifacts", "sources"));
            Directory.CreateDirectory(Path.Combine(options.OutputPath, "artifacts", "sic"));
            Directory.CreateDirectory(Path.Combine(options.OutputPath, "artifacts", "png"));
            Directory.CreateDirectory(Path.Combine(options.OutputPath, "artifacts", "webp"));
            Directory.CreateDirectory(Path.Combine(options.OutputPath, "artifacts", "rgba-functional"));

            CorpusManifest manifest = CorpusManifest.Load(options.CorpusPath);
            EnvironmentSnapshot environment = EnvironmentSnapshot.Capture(options.Seed);
            List<BenchmarkCaseResult> results = [];

            foreach (int resolution in options.Resolutions)
            {
                IReadOnlyList<FunctionalCorpusCase> corpus = FunctionalCorpus.Create(resolution, options.Seed)
                    .Where(item => manifest.CaseIds.Count == 0 || manifest.CaseIds.Contains(item.Id))
                    .ToArray();

                foreach (FunctionalCorpusCase item in corpus)
                {
                    results.Add(await RunCaseAsync(item, resolution, options));
                }
            }

            BenchmarkRunReport report = new("sic-functional-benchmark-runner-v1", manifest, environment, options, results);
            string json = JsonSerializer.Serialize(report, JsonOptions);
            await File.WriteAllTextAsync(Path.Combine(options.OutputPath, "results.json"), json);
            await File.WriteAllTextAsync(Path.Combine(options.OutputPath, "results.csv"), CsvWriter.Write(results));
            await File.WriteAllTextAsync(Path.Combine(options.OutputPath, "report.md"), MarkdownWriter.Write(report));
            await File.WriteAllTextAsync(Path.Combine(options.OutputPath, "environment.json"), JsonSerializer.Serialize(environment, JsonOptions));
            File.Copy(options.CorpusPath, Path.Combine(options.OutputPath, "corpus-manifest.json"), overwrite: true);
            Console.WriteLine($"Wrote functional benchmark report to {options.OutputPath}");
            return results.Any(result => result.Errors.Count > 0) ? 2 : 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static async Task<BenchmarkCaseResult> RunCaseAsync(FunctionalCorpusCase item, int resolution, BenchmarkOptions options)
    {
        string stem = $"{item.Id}_{resolution}";
        string sourcePath = Path.Combine(options.OutputPath, "artifacts", "sources", stem + ".rgba");
        await File.WriteAllBytesAsync(sourcePath, item.Image.Pixels.ToArray());
        ArtifactInfo source = ArtifactInfo.FromFile(sourcePath);

        List<string> errors = [];
        ArtifactInfo? sic = null;
        ArtifactInfo? png = null;
        ArtifactInfo? webp = null;
        FunctionalBenchmarkResult? functional = null;

        try
        {
            SicCompilationResult exact = new SicRasterCompiler().Compile(item.Image);
            if (exact.SerializedBytes is null)
            {
                errors.Add($"SIC Exact did not produce serialized bytes: {exact.Reason}");
            }
            else
            {
                string path = Path.Combine(options.OutputPath, "artifacts", "sic", stem + ".sic");
                await File.WriteAllBytesAsync(path, exact.SerializedBytes);
                sic = ArtifactInfo.FromFile(path);
            }
        }
        catch (Exception ex)
        {
            errors.Add($"SIC Exact baseline failed: {ex.Message}");
        }

        try
        {
            string path = Path.Combine(options.OutputPath, "artifacts", "png", stem + ".png");
            await File.WriteAllBytesAsync(path, PngRgbaEncoder.Encode(item.Image));
            png = ArtifactInfo.FromFile(path);
        }
        catch (Exception ex)
        {
            errors.Add($"PNG baseline failed: {ex.Message}");
        }

        try
        {
            webp = await WebpBaseline.ResolveAsync(item.Image, stem, options);
        }
        catch (Exception ex)
        {
            errors.Add($"WebP baseline unavailable: {ex.Message}");
        }

        if (sic is not null && png is not null && webp is not null)
        {
            FunctionalBaselineSizes baselines = new(sic.Bytes, png.Bytes, webp.Bytes);
            functional = new FunctionalBenchmarkRunner().Run(
                item.Id,
                item.Image,
                baselines,
                options.Profile == "exact"
                    ? FunctionalSynthesisProfile.ConservativeExact()
                    : FunctionalSynthesisProfile.ConservativeLossy(),
                options.Seed);
        }

        return new(item.Id, item.Category, resolution, source, sic, png, webp, functional, errors);
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    static FunctionalBenchmarkCli()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    private const string Usage = """
        SIC.Functional.BenchmarkRunner

        Required:
          --corpus <manifest>          Corpus manifest JSON.
          --resolutions 16,32,64       Comma-separated positive integer resolutions.
          --profile exact|lossy        Functional synthesis profile.
          --seed <n>                   Deterministic corpus seed.
          --output <path>              Output directory.

        Optional:
          --sic-baseline-dir <path>    Reserved for externally supplied SIC baselines.
          --webp-baseline-dir <path>   Directory containing <case>_<resolution>.webp.
        """;
}

internal sealed record BenchmarkOptions(
    string CorpusPath,
    IReadOnlyList<int> Resolutions,
    string Profile,
    int Seed,
    string? SicBaselineDir,
    string? WebpBaselineDir,
    string OutputPath)
{
    public static BenchmarkOptions Parse(string[] args)
    {
        Dictionary<string, string> values = new(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i++)
        {
            string key = args[i];
            if (!key.StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Unexpected argument '{key}'.");
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Missing value for {key}.");
            values[key] = args[++i];
        }

        string corpus = Required(values, "--corpus");
        if (!File.Exists(corpus)) throw new FileNotFoundException("Corpus manifest was not found.", corpus);
        int[] resolutions = Required(values, "--resolutions")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.TryParse(value, out int parsed) && parsed > 0
                ? parsed
                : throw new ArgumentException($"Invalid resolution '{value}'."))
            .Distinct()
            .Order()
            .ToArray();
        if (resolutions.Length == 0) throw new ArgumentException("At least one resolution is required.");

        string profile = Required(values, "--profile").ToLowerInvariant();
        if (profile is not ("exact" or "lossy")) throw new ArgumentException("--profile must be exact or lossy.");
        if (!int.TryParse(Required(values, "--seed"), out int seed)) throw new ArgumentException("--seed must be an integer.");

        return new(
            Path.GetFullPath(corpus),
            resolutions,
            profile,
            seed,
            OptionalDirectory(values, "--sic-baseline-dir"),
            OptionalDirectory(values, "--webp-baseline-dir"),
            Path.GetFullPath(Required(values, "--output")));
    }

    private static string Required(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException($"{key} is required.");

    private static string? OptionalDirectory(Dictionary<string, string> values, string key)
    {
        if (!values.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value)) return null;
        string path = Path.GetFullPath(value);
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException(path);
        return path;
    }
}

internal sealed record CorpusManifest(
    string Schema,
    string Id,
    string? Description,
    string? Source,
    string? License,
    IReadOnlySet<string> CaseIds)
{
    public static CorpusManifest Load(string path)
    {
        using FileStream stream = File.OpenRead(path);
        JsonDocument document = JsonDocument.Parse(stream);
        JsonElement root = document.RootElement;
        string schema = root.GetProperty("schema").GetString() ?? "";
        if (schema != "sic-functional-corpus-manifest-v1")
            throw new InvalidOperationException($"Unsupported corpus manifest schema '{schema}'.");

        HashSet<string> cases = new(StringComparer.Ordinal);
        if (root.TryGetProperty("cases", out JsonElement caseArray))
        {
            foreach (JsonElement item in caseArray.EnumerateArray())
            {
                string? id = item.GetProperty("id").GetString();
                if (!string.IsNullOrWhiteSpace(id)) cases.Add(id);
            }
        }

        return new(
            schema,
            root.GetProperty("id").GetString() ?? Path.GetFileNameWithoutExtension(path),
            root.TryGetProperty("description", out JsonElement description) ? description.GetString() : null,
            root.TryGetProperty("source", out JsonElement source) ? source.GetString() : null,
            root.TryGetProperty("license", out JsonElement license) ? license.GetString() : null,
            cases);
    }
}

internal sealed record EnvironmentSnapshot(
    string GeneratedUtc,
    string? Commit,
    string DotnetInfo,
    string DotnetSdks,
    string OsDescription,
    string OsArchitecture,
    int Seed,
    ToolSnapshot Cwebp,
    ToolSnapshot Dwebp)
{
    public static EnvironmentSnapshot Capture(int seed) => new(
        DateTimeOffset.UtcNow.ToString("O"),
        CaptureCommand("git", "rev-parse", "HEAD").Trim(),
        CaptureCommand("dotnet", "--info"),
        CaptureCommand("dotnet", "--list-sdks"),
        System.Runtime.InteropServices.RuntimeInformation.OSDescription,
        System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString(),
        seed,
        ToolSnapshot.Capture("cwebp"),
        ToolSnapshot.Capture("dwebp"));

    private static string CaptureCommand(string fileName, params string[] arguments)
    {
        try
        {
            ProcessStartInfo info = new(fileName)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (string argument in arguments) info.ArgumentList.Add(argument);
            using Process process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start {fileName}.");
            process.WaitForExit(15_000);
            return process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }
}

internal sealed record ToolSnapshot(bool Available, string? Path, string? Version)
{
    public static ToolSnapshot Capture(string name)
    {
        string? path = FindOnPath(name);
        if (path is null) return new(false, null, null);
        string version = CaptureVersion(path);
        return new(true, path, version);
    }

    private static string? FindOnPath(string name)
    {
        string extension = OperatingSystem.IsWindows() ? ".exe" : "";
        foreach (string directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(System.IO.Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(directory)) continue;
            string candidate = System.IO.Path.Combine(directory, name + extension);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static string CaptureVersion(string path)
    {
        try
        {
            ProcessStartInfo info = new(path)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            info.ArgumentList.Add("-version");
            using Process process = Process.Start(info) ?? throw new InvalidOperationException();
            process.WaitForExit(5_000);
            return (process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd()).Split(Environment.NewLine)[0];
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }
}

internal sealed record ArtifactInfo(string Path, int Bytes, string Sha256)
{
    public static ArtifactInfo FromFile(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        return new(System.IO.Path.GetFullPath(path), bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
    }
}

internal sealed record BenchmarkCaseResult(
    string CaseId,
    string Category,
    int Resolution,
    ArtifactInfo SourceRgba,
    ArtifactInfo? SicExact,
    ArtifactInfo? Png,
    ArtifactInfo? WebpLossless,
    FunctionalBenchmarkResult? Functional,
    IReadOnlyList<string> Errors);

internal sealed record BenchmarkRunReport(
    string Schema,
    CorpusManifest Corpus,
    EnvironmentSnapshot Environment,
    BenchmarkOptions Options,
    IReadOnlyList<BenchmarkCaseResult> Results);

internal static class WebpBaseline
{
    public static async Task<ArtifactInfo?> ResolveAsync(SicImage image, string stem, BenchmarkOptions options)
    {
        if (options.WebpBaselineDir is not null)
        {
            string supplied = Path.Combine(options.WebpBaselineDir, stem + ".webp");
            if (!File.Exists(supplied)) throw new FileNotFoundException("Supplied WebP baseline was not found.", supplied);
            string target = Path.Combine(options.OutputPath, "artifacts", "webp", stem + ".webp");
            File.Copy(supplied, target, overwrite: true);
            return ArtifactInfo.FromFile(target);
        }

        ToolSnapshot cwebp = ToolSnapshot.Capture("cwebp");
        if (!cwebp.Available || cwebp.Path is null) throw new InvalidOperationException("cwebp is not available on PATH.");

        string ppm = Path.Combine(options.OutputPath, "artifacts", "webp", stem + ".ppm");
        string webp = Path.Combine(options.OutputPath, "artifacts", "webp", stem + ".webp");
        await File.WriteAllBytesAsync(ppm, image.ToPpmRgb());
        ProcessStartInfo info = new(cwebp.Path)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        info.ArgumentList.Add("-lossless");
        info.ArgumentList.Add("-quiet");
        info.ArgumentList.Add(ppm);
        info.ArgumentList.Add("-o");
        info.ArgumentList.Add(webp);
        using Process process = Process.Start(info) ?? throw new InvalidOperationException("Could not start cwebp.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException(await process.StandardError.ReadToEndAsync());

        return ArtifactInfo.FromFile(webp);
    }
}

internal static class PngRgbaEncoder
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static byte[] Encode(SicImage image)
    {
        using MemoryStream output = new();
        output.Write(Signature);
        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr[..4], image.Width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.Slice(4, 4), image.Height);
        ihdr[8] = 8;
        ihdr[9] = 6;
        WriteChunk(output, "IHDR", ihdr);

        using MemoryStream raw = new();
        int width = checked((int)image.Width);
        int stride = checked(width * 4);
        for (int y = 0; y < image.Height; y++)
        {
            raw.WriteByte(0);
            raw.Write(image.Pixels.Slice(checked(y * stride), stride));
        }

        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(zlib);
        }

        WriteChunk(output, "IDAT", compressed.ToArray());
        WriteChunk(output, "IEND", ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, string type, ReadOnlySpan<byte> payload)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)payload.Length);
        output.Write(length);
        byte[] typeBytes = Encoding.ASCII.GetBytes(type);
        output.Write(typeBytes);
        output.Write(payload);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, Crc32(typeBytes, payload));
        output.Write(crcBytes);
    }

    private static uint Crc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> payload)
    {
        uint crc = 0xffffffffu;
        Update(type, ref crc);
        Update(payload, ref crc);
        return ~crc;
    }

    private static void Update(ReadOnlySpan<byte> bytes, ref uint crc)
    {
        foreach (byte value in bytes)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                uint mask = 0u - (crc & 1u);
                crc = (crc >> 1) ^ (0xedb88320u & mask);
            }
        }
    }
}

internal static class CsvWriter
{
    public static string Write(IReadOnlyList<BenchmarkCaseResult> results)
    {
        StringBuilder builder = new("case,category,resolution,source_sha256,sic_exact_bytes,png_bytes,webp_lossless_bytes,functional_estimated_bytes,scope,canonical_hash,errors\n");
        foreach (BenchmarkCaseResult result in results)
        {
            builder.AppendJoin(',',
                Escape(result.CaseId),
                Escape(result.Category),
                result.Resolution,
                Escape(result.SourceRgba.Sha256),
                result.SicExact?.Bytes.ToString() ?? "",
                result.Png?.Bytes.ToString() ?? "",
                result.WebpLossless?.Bytes.ToString() ?? "",
                result.Functional?.FunctionalEstimatedBytes?.ToString() ?? "",
                result.Functional?.EstimateScope?.ToString() ?? "",
                result.Functional?.CanonicalHash ?? "",
                Escape(string.Join("; ", result.Errors)));
            builder.AppendLine();
        }
        return builder.ToString();
    }

    private static string Escape(string value) =>
        value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : value;
}

internal static class MarkdownWriter
{
    public static string Write(BenchmarkRunReport report)
    {
        StringBuilder builder = new();
        builder.AppendLine("# SIC Functional Benchmark Runner");
        builder.AppendLine();
        builder.AppendLine($"- Commit: `{report.Environment.Commit}`");
        builder.AppendLine($"- Profile: `{report.Options.Profile}`");
        builder.AppendLine($"- Seed: `{report.Options.Seed}`");
        builder.AppendLine($"- Corpus: `{report.Corpus.Id}`");
        builder.AppendLine();
        builder.AppendLine("| Case | Resolution | SIC Exact | PNG | WebP lossless | Functional estimate | Scope | Status |");
        builder.AppendLine("|---|---:|---:|---:|---:|---:|---|---|");
        foreach (BenchmarkCaseResult result in report.Results)
        {
            string status = result.Errors.Count == 0 ? "ok" : string.Join("; ", result.Errors);
            builder.Append('|').Append(result.CaseId)
                .Append('|').Append(result.Resolution)
                .Append('|').Append(result.SicExact?.Bytes.ToString() ?? "missing")
                .Append('|').Append(result.Png?.Bytes.ToString() ?? "missing")
                .Append('|').Append(result.WebpLossless?.Bytes.ToString() ?? "missing")
                .Append('|').Append(result.Functional?.FunctionalEstimatedBytes?.ToString() ?? "rejected")
                .Append('|').Append(result.Functional?.EstimateScope?.ToString() ?? "n/a")
                .Append('|').Append(status.Replace("|", "/", StringComparison.Ordinal))
                .AppendLine("|");
        }
        return builder.ToString();
    }
}
