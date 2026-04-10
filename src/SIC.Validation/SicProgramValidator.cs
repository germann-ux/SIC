using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Contracts.Models.Payloads;

namespace SIC.Validation;

public sealed class SicProgramValidator
{
    public ValidationResult Validate(SicProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);

        List<string> errors = new();

        ValidateHeader(program.Header, errors);
        ValidateInstructions(program.Instructions, errors);

        return errors.Count == 0
            ? ValidationResult.Success
            : new ValidationResult(false, errors);
    }

    private static void ValidateHeader(SicHeader header, List<string> errors)
    {
        if (!string.Equals(header.Magic, SicConstants.Magic, StringComparison.Ordinal))
        {
            errors.Add("Header magic must be SIC0.");
        }

        if (header.VersionMajor != SicConstants.VersionMajor || header.VersionMinor != SicConstants.VersionMinor)
        {
            errors.Add("Unsupported SIC version.");
        }

        if (header.Endianness != SicConstants.EndiannessLittle)
        {
            errors.Add("Only little-endian files are supported.");
        }

        if (header.HeaderSize != SicConstants.HeaderSize)
        {
            errors.Add("HeaderSize must be 24 bytes in v0.1.");
        }

        if (header.CanvasWidth == 0 || header.CanvasHeight == 0)
        {
            errors.Add("Canvas dimensions must be greater than zero.");
        }

        if (header.Reserved != 0)
        {
            errors.Add("Header reserved field must be zero.");
        }

        if ((header.GlobalFlags & ~(SicConstants.GlobalFlagUsesAlpha | SicConstants.GlobalFlagUsesPalette)) != 0)
        {
            errors.Add("GlobalFlags contains unsupported bits for the minimal profile.");
        }
    }

    private static void ValidateInstructions(IReadOnlyList<SicInstruction> instructions, List<string> errors)
    {
        if (instructions.Count == 0)
        {
            errors.Add("Instruction stream cannot be empty.");
            return;
        }

        int endCount = 0;

        for (int i = 0; i < instructions.Count; i++)
        {
            SicInstruction instruction = instructions[i];

            if (instruction.Opcode == SicOpcode.End)
            {
                endCount++;
                if (i != instructions.Count - 1)
                {
                    errors.Add("END must be the last logical instruction.");
                }
            }

            if (!IsSupportedOpcode(instruction.Opcode))
            {
                errors.Add($"Opcode {instruction.Opcode} is not supported in the minimal profile.");
                continue;
            }

            ValidatePayload(instruction, errors);
        }

        if (endCount != 1)
        {
            errors.Add("Instruction stream must contain exactly one END instruction.");
        }
    }

    private static bool IsSupportedOpcode(SicOpcode opcode)
    {
        return opcode is SicOpcode.End or SicOpcode.Clear or SicOpcode.FillRect;
    }

    private static void ValidatePayload(SicInstruction instruction, List<string> errors)
    {
        switch (instruction.Opcode)
        {
            case SicOpcode.End when instruction.Payload is not EndPayload:
                errors.Add("END instruction payload is invalid.");
                break;

            case SicOpcode.Clear when instruction.Payload is not ClearPayload:
                errors.Add("CLEAR instruction payload is invalid.");
                break;

            case SicOpcode.FillRect:
                if (instruction.Payload is not FillRectPayload fillRect)
                {
                    errors.Add("FILL_RECT instruction payload is invalid.");
                    return;
                }

                if (float.IsNaN(fillRect.X) || float.IsInfinity(fillRect.X)
                    || float.IsNaN(fillRect.Y) || float.IsInfinity(fillRect.Y)
                    || float.IsNaN(fillRect.Width) || float.IsInfinity(fillRect.Width)
                    || float.IsNaN(fillRect.Height) || float.IsInfinity(fillRect.Height))
                {
                    errors.Add("FILL_RECT contains non-finite numeric values.");
                }

                if (fillRect.Width <= 0 || fillRect.Height <= 0)
                {
                    errors.Add("FILL_RECT width and height must be greater than zero.");
                }

                break;
        }
    }
}
