using System.Collections.Immutable;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;

namespace SIC.Functional.Contracts.Expressions;

public sealed class FunctionalExpression
{
    private FunctionalExpression(ImmutableArray<FunctionalNode> nodes, ImmutableArray<float> parameters, ushort rootNode,
        FunctionalValueType outputType, FunctionalBounds evaluationBounds, FunctionalSearchLimits limits)
    {
        Nodes = nodes;
        Parameters = parameters;
        RootNode = rootNode;
        OutputType = outputType;
        EvaluationBounds = evaluationBounds;
        Limits = limits;
    }

    public ImmutableArray<FunctionalNode> Nodes { get; }
    public ImmutableArray<float> Parameters { get; }
    public ushort RootNode { get; }
    public FunctionalValueType OutputType { get; }
    public FunctionalBounds EvaluationBounds { get; }
    public FunctionalSearchLimits Limits { get; }

    public static FunctionalExpression CreateValidated(IEnumerable<FunctionalNode> nodes, IEnumerable<float> parameters,
        ushort rootNode, FunctionalValueType outputType, FunctionalBounds evaluationBounds, FunctionalSearchLimits limits)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(limits);
        var nodeCopy = nodes.Select(n => n is null
            ? throw new ArgumentException("Nodes cannot contain null values.", nameof(nodes))
            : new FunctionalNode(n.Opcode, n.OutputType, n.Inputs, n.Immediate)).ToImmutableArray();
        var parameterCopy = parameters.ToImmutableArray();
        if (nodeCopy.IsEmpty || nodeCopy.Length > limits.MaximumNodes) throw new ArgumentException("Node count is outside the configured limits.", nameof(nodes));
        if (rootNode >= nodeCopy.Length) throw new ArgumentOutOfRangeException(nameof(rootNode));
        if (parameterCopy.Length > limits.MaximumParameters) throw new ArgumentException("Parameter count exceeds the configured limit.", nameof(parameters));
        if (parameterCopy.Any(value => !float.IsFinite(value))) throw new ArgumentException("Parameters must be finite.", nameof(parameters));
        if (evaluationBounds.Width <= 0 || evaluationBounds.Height <= 0)
            throw new ArgumentException("Evaluation bounds must have positive dimensions.", nameof(evaluationBounds));
        try
        {
            _ = checked(evaluationBounds.X + evaluationBounds.Width);
            _ = checked(evaluationBounds.Y + evaluationBounds.Height);
        }
        catch (OverflowException exception)
        {
            throw new ArgumentException("Evaluation bounds overflow their coordinate range.", nameof(evaluationBounds), exception);
        }
        return new(nodeCopy, parameterCopy, rootNode, outputType, evaluationBounds, limits);
    }
}
