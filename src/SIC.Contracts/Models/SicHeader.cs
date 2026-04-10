namespace SIC.Contracts.Models;

public sealed record SicHeader(
    string Magic,
    byte VersionMajor,
    byte VersionMinor,
    byte Endianness,
    byte HeaderSize,
    uint CanvasWidth,
    uint CanvasHeight,
    uint GlobalFlags,
    uint Reserved);
