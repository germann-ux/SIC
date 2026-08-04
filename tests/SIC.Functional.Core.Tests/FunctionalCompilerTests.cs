using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;
using System.Globalization;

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

    [Fact]
    public void EnabledOpcodeTableHasStableArityAndOutputValidation()
    {
        foreach (FunctionalOpcode opcode in Enum.GetValues<FunctionalOpcode>())
        {
            int arity = Arity(opcode);
            var valid = ExpressionFor(opcode, arity);
            Assert.True(FunctionalExpressionCompiler.Compile(valid).Success, opcode.ToString());

            int invalidArity = arity == 0 ? 1 : arity - 1;
            var invalid = ExpressionFor(opcode, invalidArity);
            var rejected = FunctionalExpressionCompiler.Compile(invalid);
            Assert.False(rejected.Success);
            Assert.Null(rejected.Expression);
            Assert.Contains(rejected.Errors, error => error.Code == "Arity");

            var wrongTypeNodes = valid.Nodes.ToArray();
            var root = wrongTypeNodes[^1];
            wrongTypeNodes[^1] = new(root.Opcode,
                root.OutputType == FunctionalValueType.Scalar ? FunctionalValueType.Vec2 : FunctionalValueType.Scalar,
                root.Inputs, root.Immediate);
            var wrongType = FunctionalExpression.CreateValidated(wrongTypeNodes, valid.Parameters, valid.RootNode,
                wrongTypeNodes[^1].OutputType, valid.EvaluationBounds, valid.Limits);
            Assert.Contains(FunctionalExpressionCompiler.Compile(wrongType).Errors,
                error => error.Code == "OutputType");
        }
    }

    [Fact]
    public void CompilerDistinguishesInputRootDepthAndStaticBudgetFailures()
    {
        var outside = Create(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0, 42]));
        Assert.Contains(FunctionalExpressionCompiler.Compile(outside).Errors, error => error.Code == "InputIndex");

        var future = Create(new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [0, 1]));
        Assert.Contains(FunctionalExpressionCompiler.Compile(future).Errors, error => error.Code == "FutureReference");

        FunctionalNode[] vecInputNodes = [
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 2),
            new(FunctionalOpcode.MakeVec2, FunctionalValueType.Vec2, [0, 1]),
            new(FunctionalOpcode.Add, FunctionalValueType.Scalar, [2, 0])];
        var vecInput = FunctionalExpression.CreateValidated(vecInputNodes, [], 3, FunctionalValueType.Scalar,
            new(0, 0, 1, 1), FunctionalSearchLimits.Conservative());
        Assert.Contains(FunctionalExpressionCompiler.Compile(vecInput).Errors, error => error.Code == "InputType");

        var rootType = FunctionalExpression.CreateValidated(
            [new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1)], [], 0,
            FunctionalValueType.Vec2, new(0, 0, 1, 1), FunctionalSearchLimits.Conservative());
        Assert.Contains(FunctionalExpressionCompiler.Compile(rootType).Errors, error => error.Code == "RootType");

        var depthLimits = new FunctionalSearchLimits(8, 2, 0, 100, maximumCompileWork: 100);
        var tooDeep = FunctionalExpression.CreateValidated([
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Absolute, FunctionalValueType.Scalar, [0]),
            new(FunctionalOpcode.Absolute, FunctionalValueType.Scalar, [1])], [], 2,
            FunctionalValueType.Scalar, new(0, 0, 1, 1), depthLimits);
        Assert.Contains(FunctionalExpressionCompiler.Compile(tooDeep).Errors, error => error.Code == "DepthLimit");

        var budgetLimits = new FunctionalSearchLimits(8, 8, 0, 100, maximumCompileWork: 2);
        var overBudget = FunctionalExpression.CreateValidated([
            new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1),
            new(FunctionalOpcode.Absolute, FunctionalValueType.Scalar, [0])], [], 1,
            FunctionalValueType.Scalar, new(0, 0, 1, 1), budgetLimits);
        Assert.Contains(FunctionalExpressionCompiler.Compile(overBudget).Errors, error => error.Code == "StaticBudget");
    }

    [Fact]
    public void CanonicalFormIsCultureIndependentAndCompileWorkIsAuditable()
    {
        var expression = Create(new FunctionalNode(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1.25f));
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var compiled = FunctionalExpressionCompiler.Compile(expression).Expression;
            Assert.Contains("1.25", compiled.CanonicalForm);
            Assert.DoesNotContain("1,25", compiled.CanonicalForm);
            Assert.Equal((ulong)1, compiled.CompileWork.StaticUnits);
            Assert.Equal(1, compiled.CompileWork.Nodes);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void NonFiniteImmediateAndIntermediateOverflowFailBeforeProducingValues()
    {
        var invalid = Create(new FunctionalNode(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: float.NaN));
        var rejected = FunctionalExpressionCompiler.Compile(invalid);
        Assert.False(rejected.Success);
        Assert.Null(rejected.Expression);
        Assert.Contains(rejected.Errors, error => error.Code == "NonFiniteImmediate");

        var overflow = Create(new FunctionalNode(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: float.MaxValue),
            new FunctionalNode(FunctionalOpcode.Multiply, FunctionalValueType.Scalar, [0, 0]));
        var compiled = FunctionalExpressionCompiler.Compile(overflow).Expression;
        Assert.Throws<ArithmeticException>(() => FunctionalEvaluator.Evaluate(compiled, 0, 0));
    }

    private static FunctionalExpression ExpressionFor(FunctionalOpcode opcode, int suppliedArity)
    {
        int expectedArity = Arity(opcode);
        int prerequisiteCount = Math.Max(expectedArity, suppliedArity);
        var nodes = Enumerable.Range(0, prerequisiteCount)
            .Select(_ => new FunctionalNode(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1))
            .ToList();
        var outputType = opcode == FunctionalOpcode.MakeVec2 ? FunctionalValueType.Vec2 : FunctionalValueType.Scalar;
        float immediate = opcode == FunctionalOpcode.Parameter ? 0 : opcode == FunctionalOpcode.Constant ? 1 : 0;
        nodes.Add(new(opcode, outputType, Enumerable.Range(0, suppliedArity).Select(index => (ushort)index), immediate));
        return FunctionalExpression.CreateValidated(nodes, opcode == FunctionalOpcode.Parameter ? [1f] : [],
            (ushort)(nodes.Count - 1), outputType, new(0, 0, 2, 2), FunctionalSearchLimits.Conservative());
    }

    private static int Arity(FunctionalOpcode opcode) => opcode switch
    {
        FunctionalOpcode.Constant or FunctionalOpcode.InputX or FunctionalOpcode.InputY or
            FunctionalOpcode.InputT or FunctionalOpcode.Parameter => 0,
        FunctionalOpcode.Absolute => 1,
        FunctionalOpcode.Add or FunctionalOpcode.Subtract or FunctionalOpcode.Multiply or
            FunctionalOpcode.Minimum or FunctionalOpcode.Maximum or FunctionalOpcode.MakeVec2 => 2,
        FunctionalOpcode.CircleSdf => 5,
        FunctionalOpcode.RectangleSdf => 6,
        FunctionalOpcode.SegmentSdf => 7,
        _ => throw new ArgumentOutOfRangeException(nameof(opcode))
    };
}
