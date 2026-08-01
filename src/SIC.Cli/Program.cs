using System.Buffers.Binary;
using SIC.Runtime;
using SIC.Compiler;
using SIC.Selection;
using SIC.Benchmarking;

if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

string command = args[0].Trim().ToLowerInvariant();

try
{
    switch (command)
    {
        case "sample":
            return RunSample(args);
        case "render":
            return RunRender(args);
        case "compile":
            return RunCompile(args);
        case "select":
            return RunSelect(args);
        case "benchmark":
            return RunBenchmark(args);
        case "help":
        case "--help":
        case "-h":
            PrintUsage();
            return 0;
        default:
            Console.Error.WriteLine($"Unknown command: {command}");
            PrintUsage();
            return 1;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static int RunSample(string[] args)
{
    if (args.Length != 2)
    {
        Console.Error.WriteLine("Usage: sic sample <output.sic>");
        return 1;
    }

    string outputPath = args[1];
    byte[] bytes = BuildMinimalSic();
    File.WriteAllBytes(outputPath, bytes);
    Console.WriteLine($"Sample SIC written to: {Path.GetFullPath(outputPath)}");

    return 0;
}

static int RunRender(string[] args)
{
    if (args.Length != 3)
    {
        Console.Error.WriteLine("Usage: sic render <input.sic> <output.ppm>");
        return 1;
    }

    string inputPath = args[1];
    string outputPath = args[2];

    if (!File.Exists(inputPath))
    {
        Console.Error.WriteLine($"Input file not found: {Path.GetFullPath(inputPath)}");
        return 1;
    }

    byte[] sicBytes = File.ReadAllBytes(inputPath);
    SicExecutionPipeline pipeline = new();
    var image = pipeline.LoadValidateExecuteRender(sicBytes);
    image.SavePpm(outputPath);

    Console.WriteLine($"Rendered image written to: {Path.GetFullPath(outputPath)}");
    return 0;
}

static int RunCompile(string[] args)
{
    if (args.Length != 3) { Console.Error.WriteLine("Usage: sic compile <input.png> <output.sic>"); return 1; }
    byte[] source = File.ReadAllBytes(args[1]);
    SicCompilationResult result = new SicPngCompiler().Compile(source, requireSmallerThanSource: false);
    if (!result.Accepted || result.SerializedBytes is null) { Console.Error.WriteLine(result.Reason); return 2; }
    File.WriteAllBytes(args[2], result.SerializedBytes);
    Console.WriteLine($"Compiled {result.InstructionCount} instructions to {result.SerializedBytes.Length} bytes.");
    return 0;
}

static int RunSelect(string[] args)
{
    if (args.Length != 2) { Console.Error.WriteLine("Usage: sic select <input.png>"); return 1; }
    var image = new SicPngDecoder().Decode(File.ReadAllBytes(args[1]));
    SicFormatDecision decision = new SicFormatSelector().Select(image);
    Console.WriteLine($"{decision.Choice}: score={decision.StructuralScore:F3}; {decision.Reason}");
    return 0;
}

static int RunBenchmark(string[] args)
{
    if (args.Length is < 2 or > 3) { Console.Error.WriteLine("Usage: sic benchmark <input.png> [baseline.webp]"); return 1; }
    byte[] png = File.ReadAllBytes(args[1]); byte[]? webP = args.Length == 3 ? File.ReadAllBytes(args[2]) : null;
    SicBenchmarkResult result = new SicBenchmarkRunner().Run(Path.GetFileName(args[1]), png, webP);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return 0;
}

static void PrintUsage()
{
    Console.WriteLine("SIC CLI");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  sample <output.sic>           Create a minimal valid SIC file");
    Console.WriteLine("  render <input.sic> <output.ppm>  Render SIC file into PPM image");
    Console.WriteLine("  compile <input.png> <output.sic> Compile supported PNG into exact SIC runs");
    Console.WriteLine("  select <input.png>                 Recommend SIC, PNG, or WebP");
    Console.WriteLine("  benchmark <input.png> [webp]       Emit reproducible size/time metrics as JSON");
}

static byte[] BuildMinimalSic()
{
    byte[] instructionStream = BuildInstructionStream();

    using MemoryStream ms = new();
    using BinaryWriter bw = new(ms);

    bw.Write(new byte[] { (byte)'S', (byte)'I', (byte)'C', (byte)'0' });
    bw.Write((byte)0);
    bw.Write((byte)1);
    bw.Write((byte)1);
    bw.Write((byte)24);
    bw.Write((uint)4);
    bw.Write((uint)4);
    bw.Write((uint)1);
    bw.Write((uint)0);

    bw.Write(new byte[] { (byte)'C', (byte)'O', (byte)'D', (byte)'E' });
    bw.Write((uint)instructionStream.Length);
    bw.Write((ushort)1);
    bw.Write((ushort)0);
    bw.Write((uint)0);

    bw.Write(instructionStream);

    return ms.ToArray();
}

static byte[] BuildInstructionStream()
{
    using MemoryStream ms = new();
    using BinaryWriter bw = new(ms);

    bw.Write((byte)0x01);
    bw.Write((byte)0x00);
    bw.Write((ushort)4);
    bw.Write((byte)0);
    bw.Write((byte)0);
    bw.Write((byte)0);
    bw.Write((byte)255);

    bw.Write((byte)0x02);
    bw.Write((byte)0x00);
    bw.Write((ushort)20);

    Span<byte> f32 = stackalloc byte[4];
    BinaryPrimitives.WriteSingleLittleEndian(f32, 1f);
    bw.Write(f32);
    BinaryPrimitives.WriteSingleLittleEndian(f32, 1f);
    bw.Write(f32);
    BinaryPrimitives.WriteSingleLittleEndian(f32, 2f);
    bw.Write(f32);
    BinaryPrimitives.WriteSingleLittleEndian(f32, 2f);
    bw.Write(f32);

    bw.Write((byte)255);
    bw.Write((byte)0);
    bw.Write((byte)0);
    bw.Write((byte)255);

    bw.Write((byte)0x00);
    bw.Write((byte)0x00);
    bw.Write((ushort)0);

    return ms.ToArray();
}
