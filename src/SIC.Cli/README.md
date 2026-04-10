# SIC.Cli

Minimal command-line tooling for manual end-to-end validation of SIC.

## Commands

- `sample <output.sic>`: writes a minimal valid SIC file.
- `render <input.sic> <output.ppm>`: loads, validates, executes, and renders to a PPM image.

## Example

```powershell
dotnet run --project .\src\SIC.Cli\SIC.Cli.csproj -- sample .\sample.sic
dotnet run --project .\src\SIC.Cli\SIC.Cli.csproj -- render .\sample.sic .\sample.ppm
```