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
}
