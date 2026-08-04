using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;

namespace SIC.Functional.Core.Tests;

public sealed class FunctionalCompilerTests
{
    private static FunctionalExpression Create(params FunctionalNode[] nodes) => FunctionalExpression.CreateValidated(nodes, [],
        (ushort)(nodes.Length - 1), FunctionalValueType.Scalar, new FunctionalBounds(0, 0, 8, 8), FunctionalSearchLimits.Conservative());

    [Fact]
    public void EveryEnabledArithmeticOpcodeEvaluatesDeterministically()
    {
        var expression = Create(
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 3),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2),
            new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0, 1]),
            new(FunctionalOpcode.Subtract, FunctionalValueType.Scalar, [2, 1]),
            new(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [3, 1]),
            new(FunctionalOpcode.Minimum, FunctionalValueType.Scalar, [4, 0]),
            new(FunctionalOpcode.Maximum, FunctionalValueType.Scalar, [5, 1]),
            new(FunctionalOpcode.Subtract, FunctionalValueType.Scalar, [1, 6]),
            new(FunctionalOpcode.Absolute, FunctionalValueType.Scalar, [7]));
        var compiled = FunctionalExpressionCompiler.Compile(expression);
        Assert.True(compiled.Success);
        Assert.Equal(1f, FunctionalEvaluator.Evaluate(compiled.Expression, 0, 0).Value);
        Assert.Equal(compiled.Expression.CanonicalForm, FunctionalExpressionCompiler.Compile(expression).Expression.CanonicalForm);
    }

    [Fact]
    public void FutureReferencesAndBadArityReturnStructuredErrors()
    {
        var expression = Create(new FunctionalNode(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0]));
        var result = FunctionalExpressionCompiler.Compile(expression);
        Assert.False(result.Success);
        Assert.Equal("Arity", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void GeneratedValidScalarProgramsNeverProduceNonFiniteValues()
    {
        for (int seed = 1; seed <= 100; seed++)
        {
            float a = (seed % 17) - 8;
            var expression = Create(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: a),
                new(FunctionalOpcode.InputX, FunctionalValueType.Scalar),
                new(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [0, 1]),
                new(FunctionalOpcode.Absolute, FunctionalValueType.Scalar, [2]));
            var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
            Assert.True(float.IsFinite(FunctionalEvaluator.Evaluate(compiled, seed + 0.5f, 0).Value));
        }
    }

    [Fact]
    public void CanonicalFormIncludesEvaluationBounds()
    {
        FunctionalExpression At(FunctionalBounds bounds) => FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1)], [], 0,
            FunctionalValueType.Scalar, bounds, FunctionalSearchLimits.Conservative());
        string first = FunctionalExpressionCompiler.Compile(At(new(0, 0, 2, 2))).Expression.CanonicalForm;
        string second = FunctionalExpressionCompiler.Compile(At(new(1, 0, 2, 2))).Expression.CanonicalForm;
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void CompilerRejectsUnreachableNodesBeforeEvaluation()
    {
        var expression = Create(
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: -1),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: float.MaxValue),
            new(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [1, 1]));
        var result = FunctionalExpressionCompiler.Compile(FunctionalExpression.CreateValidated(
            expression.Nodes, expression.Parameters, 0, FunctionalValueType.Scalar,
            expression.EvaluationBounds, expression.Limits));
        Assert.False(result.Success);
        Assert.Contains(result.Errors, error => error.Code == "UnreachableNode");
    }
}
