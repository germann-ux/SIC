using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Synthesis.Fitting;

namespace SIC.Functional.Synthesis.Tests;

public sealed class FunctionalQuantizerTests
{
    [Fact]
    public void QuantizesConstantsAndParametersWithTiesToEven()
    {
        var expression = FunctionalExpression.CreateValidated([new(FunctionalOpcode.Constant, FunctionalValueType.Scalar, immediate: 1.25f)], [2.75f], 0,
            FunctionalValueType.Scalar, new FunctionalBounds(0,0,1,1), FunctionalSearchLimits.Conservative());
        var result = FunctionalQuantizer.Quantize(expression, 0.5f);
        Assert.Equal(1f, result.Nodes[0].Immediate);
        Assert.Equal(3f, result.Parameters[0]);
    }
}
