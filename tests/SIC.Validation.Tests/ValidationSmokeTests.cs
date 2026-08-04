using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Validation.Tests;

public sealed class ValidationSmokeTests
{
    [Fact]
    public void ValidatorAcceptsMinimalProgramAndRejectsBadMagic()
    {
        var instructions = new SicInstruction[]
        {
            new(SicOpcode.Clear, new ClearPayload(new(0, 0, 0, 0))),
            new(SicOpcode.End, EndPayload.Instance)
        };
        var valid = new SicProgram(new(SicConstants.Magic, 0, 1, SicConstants.EndiannessLittle, SicConstants.HeaderSize, 1, 1, SicConstants.GlobalFlagUsesAlpha, 0), instructions);
        var invalid = valid with { Header = valid.Header with { Magic = "BAD!" } };
        var validator = new SicProgramValidator();

        Assert.True(validator.Validate(valid).IsValid);
        Assert.Contains(validator.Validate(invalid).Errors, error => error.Contains("magic", StringComparison.OrdinalIgnoreCase));
    }
}
