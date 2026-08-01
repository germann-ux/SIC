using SIC.Contracts.Enums;
using SIC.Contracts.Models;
using SIC.Format;
using SIC.Rendering;
using SIC.Validation;

namespace SIC.Runtime;

public sealed class SicExecutionPipeline
{
    private readonly SicBinaryLoader _loader;
    private readonly SicProgramValidator _validator;
    private readonly SicRenderer _renderer;

    public SicExecutionPipeline()
        : this(new SicBinaryLoader(), new SicProgramValidator(), new SicRenderer())
    {
    }

    public SicExecutionPipeline(SicBinaryLoader loader, SicProgramValidator validator, SicRenderer renderer)
    {
        _loader = loader ?? throw new ArgumentNullException(nameof(loader));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public SicImage LoadValidateExecuteRender(byte[] sicBytes)
    {
        SicProgram program = _loader.Load(sicBytes);

        ValidationResult validation = _validator.Validate(program);
        if (!validation.IsValid)
        {
            string details = string.Join(Environment.NewLine, validation.Errors);
            throw new SicExecutionException($"SIC validation failed:{Environment.NewLine}{details}");
        }

        List<SicInstruction> executableInstructions = new();
        foreach (SicInstruction instruction in program.Instructions)
        {
            executableInstructions.Add(instruction);
            if (instruction.Opcode == SicOpcode.End)
            {
                break;
            }
        }

        return _renderer.Render(program.Header.CanvasWidth, program.Header.CanvasHeight, executableInstructions, program.SymbolTable);
    }
}
