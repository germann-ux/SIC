using SIC.Functional.Contracts.Expressions;

namespace SIC.Functional.Synthesis.Fitting;

public static class FunctionalQuantizer
{
    public static FunctionalExpression Quantize(FunctionalExpression expression, float step)
    {
        ArgumentNullException.ThrowIfNull(expression);
        if (!float.IsFinite(step) || step <= 0f) throw new ArgumentOutOfRangeException(nameof(step));
        static float NormalizeZero(float value) => value == 0f ? 0f : value;
        float QuantizeValue(float value)
        {
            double roundedUnits = Math.Round((double)value / step, MidpointRounding.ToEven);
            double quantized = roundedUnits * step;
            if (quantized >= float.MaxValue) return float.MaxValue;
            if (quantized <= float.MinValue) return float.MinValue;
            return NormalizeZero((float)quantized);
        }
        var nodes = expression.Nodes.Select(node => new FunctionalNode(node.Opcode, node.OutputType, node.Inputs,
            node.Opcode is FunctionalOpcode.Constant ? QuantizeValue(node.Immediate) : node.Immediate));
        var parameters = expression.Parameters.Select(QuantizeValue);
        return FunctionalExpression.CreateValidated(nodes, parameters, expression.RootNode, expression.OutputType,
            expression.EvaluationBounds, expression.Limits);
    }
}
