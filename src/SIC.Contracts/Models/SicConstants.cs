namespace SIC.Contracts.Models;

public static class SicConstants
{
    public const string Magic = "SIC0";
    public const byte VersionMajor = 0;
    public const byte VersionMinor = 1;
    public const byte EndiannessLittle = 1;
    public const byte HeaderSize = 24;

    public const uint GlobalFlagUsesAlpha = 1u << 0;
    public const uint GlobalFlagUsesPalette = 1u << 1;
    public const uint GlobalFlagHasSymbols = 1u << 2;
    public const uint GlobalFlagHasPatterns = 1u << 3;

    public const int MaximumCanvasDimension = 16_384;
    public const ulong MaximumCanvasPixels = 67_108_864;
    public const int MaximumChunks = 4_096;
    public const int MaximumChunkPayloadBytes = 64 * 1024 * 1024;
    public const int MaximumInstructionsPerStream = 1_000_000;
    public const int MaximumExecutedInstructions = 2_000_000;
    public const int MaximumStateDepth = 1_024;
    public const int MaximumSymbolDepth = 64;
    public const int MaximumSymbols = 65_535;
    public const int MaximumPatterns = 65_535;
    public const int MaximumPaletteColors = 65_535;
}
