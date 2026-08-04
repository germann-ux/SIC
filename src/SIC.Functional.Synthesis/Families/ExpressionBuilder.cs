using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;

namespace SIC.Functional.Synthesis.Families;

internal sealed class ExpressionBuilder(FunctionalBounds bounds, FunctionalSearchLimits limits)
{
    private readonly List<FunctionalNode> _nodes = [];
    public ushort X() => Add(new(FunctionalOpcode.InputX, FunctionalValueType.Scalar));
    public ushort Y() => Add(new(FunctionalOpcode.InputY, FunctionalValueType.Scalar));
    public ushort Constant(float value) => Add(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: value));
    public ushort Binary(FunctionalOpcode opcode, ushort left, ushort right) => Add(new(opcode, FunctionalValueType.Scalar, [left, right]));
    public FunctionalExpression Build(ushort root) => FunctionalExpression.CreateValidated(_nodes, [], root, FunctionalValueType.Scalar, bounds, limits);
    private ushort Add(FunctionalNode node) { _nodes.Add(node); return checked((ushort)(_nodes.Count - 1)); }
}
