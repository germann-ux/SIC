using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;

namespace SIC.Functional.Core.Tests;

public sealed class Vec2AndFuzzTests
{
    [Fact]
    public void ParametricVec2UsesNormalizedTDeterministically()
    {
        FunctionalNode[] nodes = [new(FunctionalOpcode.InputT, FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 4),
            new(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [0,1]),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2),
            new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [2,3]),
            new(FunctionalOpcode.MakeVec2, FunctionalValueType.Vec2, [2,4])];
        var expression = FunctionalExpression.CreateValidated(nodes, [], 5, FunctionalValueType.Vec2,
            new(0,0,8,8), FunctionalSearchLimits.Conservative());
        var compiled = FunctionalExpressionCompiler.Compile(expression);
        Assert.True(compiled.Success);
        var point = FunctionalEvaluator.EvaluateVec2(compiled.Expression, .5f);
        Assert.Equal(2, point.X); Assert.Equal(4, point.Y);
        Assert.Equal((ulong)nodes.Length, point.WorkUnits);
    }

    [Fact]
    public void DeterministicDagFuzzRejectsInvalidGraphsWithoutProducingHandles()
    {
        var random = new Random(7319); var limits = FunctionalSearchLimits.Conservative();
        for (int attempt=0; attempt<500; attempt++)
        {
            int count=random.Next(1,20); var nodes=new List<FunctionalNode>();
            for(int i=0;i<count;i++)
            {
                var opcode=(FunctionalOpcode)random.Next(0,256); int inputs=random.Next(0,8);
                nodes.Add(new(opcode, FunctionalValueType.Scalar, Enumerable.Range(0,inputs).Select(_=>(ushort)random.Next(0,count)), random.NextSingle()*10-5));
            }
            var expression=FunctionalExpression.CreateValidated(nodes, [], (ushort)(count-1), FunctionalValueType.Scalar, new FunctionalBounds(-4,-4,8,8), limits);
            var errors=FunctionalProgramValidator.Validate(expression);
            var compiled=FunctionalExpressionCompiler.Compile(expression);
            Assert.Equal(errors.Count==0, compiled.Success);
            if(compiled.Success) Assert.True(float.IsFinite(FunctionalEvaluator.Evaluate(compiled.Expression,.5f,.5f).Value));
        }
    }

    [Fact]
    public void SignedZeroIsNormalizedAndSubnormalInputsRemainFinite()
    {
        FunctionalNode[] nodes=[new(FunctionalOpcode.Constant,FunctionalValueType.Scalar,immediate:-0f)];
        var expression=FunctionalExpression.CreateValidated(nodes,[],0,FunctionalValueType.Scalar,new(0,0,1,1),FunctionalSearchLimits.Conservative());
        var compiled=FunctionalExpressionCompiler.Compile(expression).Expression;
        float zero=FunctionalEvaluator.Evaluate(compiled,float.Epsilon,float.Epsilon).Value;
        Assert.Equal(0,BitConverter.SingleToInt32Bits(zero));
        Assert.Equal(FunctionalSubnormalPolicy.Preserve,FunctionalNumericPolicy.ReproducibleFloat32().Subnormals);
    }
}
