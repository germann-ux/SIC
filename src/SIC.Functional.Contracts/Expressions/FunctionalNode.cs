using System.Collections.Immutable;

namespace SIC.Functional.Contracts.Expressions;

public sealed record FunctionalNode
{
    public FunctionalNode(FunctionalOpcode opcode, FunctionalValueType outputType, IEnumerable<ushort>? inputs = null, float immediate = 0)
    {
        Opcode = opcode;
        OutputType = outputType;
        Inputs = inputs?.ToImmutableArray() ?? ImmutableArray<ushort>.Empty;
        Immediate = immediate;
    }

    public FunctionalOpcode Opcode { get; }
    public FunctionalValueType OutputType { get; }
    public ImmutableArray<ushort> Inputs { get; }
    public float Immediate { get; }
}
