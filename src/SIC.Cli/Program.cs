using System.Buffers.Binary;
using SIC.Runtime;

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

static void PrintUsage()
{
    Console.WriteLine("SIC CLI");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  sample <output.sic>           Create a minimal valid SIC file");
    Console.WriteLine("  render <input.sic> <output.ppm>  Render SIC file into PPM image");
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
