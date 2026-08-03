using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;

namespace SIC.Functional.Core.Tests;

public sealed class SdfPrimitiveTests
{
    [Theory]
    [InlineData(FunctionalOpcode.RectangleSdf, 6)]
    [InlineData(FunctionalOpcode.SegmentSdf, 7)]
    public void NewSdfPrimitivesCompileAndEvaluateFinite(FunctionalOpcode opcode, int arity)
    {
        var nodes = new List<FunctionalNode>();
        for (int i=0;i<arity;i++) nodes.Add(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: i is 4 or 5 ? 2 : 0));
        nodes.Add(new(opcode, FunctionalValueType.Scalar, Enumerable.Range(0,arity).Select(i=>(ushort)i)));
        var expression = FunctionalExpression.CreateValidated(nodes, [], (ushort)(nodes.Count-1), FunctionalValueType.Scalar,
            new FunctionalBounds(0,0,4,4), FunctionalSearchLimits.Conservative());
        var result = FunctionalExpressionCompiler.Compile(expression);
        Assert.True(result.Success);
        Assert.True(float.IsFinite(FunctionalEvaluator.Evaluate(result.Expression, .5f, .5f).Value));
    }
}
