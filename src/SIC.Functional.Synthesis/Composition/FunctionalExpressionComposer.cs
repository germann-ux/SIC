using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Core;

namespace SIC.Functional.Synthesis.Composition;

public enum FunctionalBooleanOperation : byte { Union, Intersection, Difference }

public static class FunctionalExpressionComposer
{
    public static FunctionalExpression Compose(FunctionalExpression left, FunctionalExpression right, FunctionalBooleanOperation operation)
    {
        ArgumentNullException.ThrowIfNull(left); ArgumentNullException.ThrowIfNull(right);
        var limits = left.Limits;
        if (right.Limits != limits) throw new ArgumentException("Expressions must use the same limits.", nameof(right));
        var nodes = new List<FunctionalNode>(left.Nodes);
        int parameterOffset = left.Parameters.Length;
        int nodeOffset = nodes.Count;
        foreach (var node in right.Nodes)
        {
            float immediate = node.Opcode == FunctionalOpcode.Parameter ? node.Immediate + parameterOffset : node.Immediate;
            nodes.Add(new(node.Opcode, node.OutputType, node.Inputs.Select(input => checked((ushort)(input + nodeOffset))), immediate));
        }
        ushort leftRoot = left.RootNode, rightRoot = checked((ushort)(right.RootNode + nodeOffset));
        ushort root;
        switch (operation)
        {
            case FunctionalBooleanOperation.Union:
                nodes.Add(new(FunctionalOpcode.Minimum, FunctionalValueType.Scalar, [leftRoot, rightRoot])); root = checked((ushort)(nodes.Count - 1)); break;
            case FunctionalBooleanOperation.Intersection:
                nodes.Add(new(FunctionalOpcode.Maximum, FunctionalValueType.Scalar, [leftRoot, rightRoot])); root = checked((ushort)(nodes.Count - 1)); break;
            case FunctionalBooleanOperation.Difference:
                nodes.Add(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 0));
                ushort zero = checked((ushort)(nodes.Count - 1));
                nodes.Add(new(FunctionalOpcode.Subtract, FunctionalValueType.Scalar, [zero, rightRoot]));
                ushort negated = checked((ushort)(nodes.Count - 1));
                nodes.Add(new(FunctionalOpcode.Maximum, FunctionalValueType.Scalar, [leftRoot, negated])); root = checked((ushort)(nodes.Count - 1)); break;
            default: throw new ArgumentOutOfRangeException(nameof(operation));
        }
        var bounds = UnionBounds(left.EvaluationBounds, right.EvaluationBounds);
        var parameters = left.Parameters.Concat(right.Parameters);
        return FunctionalExpression.CreateValidated(nodes, parameters, root, FunctionalValueType.Scalar, bounds, limits);
    }

    public static string CanonicalHash(FunctionalExpression expression)
    {
        var compiled = FunctionalExpressionCompiler.Compile(expression);
        if (!compiled.Success) throw new ArgumentException("Expression does not compile.", nameof(expression));
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(compiled.Expression.CanonicalForm))).ToLowerInvariant();
    }

    private static FunctionalBounds UnionBounds(FunctionalBounds a, FunctionalBounds b)
    {
        int left = Math.Min(a.X, b.X), top = Math.Min(a.Y, b.Y);
        int right = Math.Max(checked(a.X + a.Width), checked(b.X + b.Width));
        int bottom = Math.Max(checked(a.Y + a.Height), checked(b.Y + b.Height));
        return new(left, top, checked(right - left), checked(bottom - top));
    }
}
