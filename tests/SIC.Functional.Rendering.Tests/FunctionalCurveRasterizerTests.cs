using SIC.Contracts.Models;
using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Core;

namespace SIC.Functional.Rendering.Tests;

public sealed class FunctionalCurveRasterizerTests
{
    [Fact]
    public void FixedSamplingCurveAndAntialiasingAreByteRepeatable()
    {
        FunctionalNode[] nodes=[new(FunctionalOpcode.InputT,FunctionalValueType.Scalar),new(FunctionalOpcode.Constant,FunctionalValueType.Scalar,immediate:7),
            new(FunctionalOpcode.Multiply,FunctionalValueType.Scalar,[0,1]),new(FunctionalOpcode.MakeVec2,FunctionalValueType.Vec2,[2,2])];
        var expression=FunctionalExpression.CreateValidated(nodes,[],3,FunctionalValueType.Vec2,new(0,0,8,8),FunctionalSearchLimits.Conservative());
        var compiled=FunctionalExpressionCompiler.Compile(expression).Expression;
        byte[] Render()=>new FunctionalRasterizer().RasterizeCurve(8,8,compiled,FunctionalApplication.Stroke(new SicColor(10,20,30,255),1),
            FunctionalCoveragePolicy.FixedFourSamples,16,new()).Pixels.ToArray();
        var first=Render(); Assert.Equal(first,Render());
        Assert.Contains(first.Where((_,index)=>index%4==3),alpha=>alpha is >0 and <255);
    }

    [Fact]
    public void MaskFourSampleCoverageUsesFixedRationalOffsets()
    {
        FunctionalNode[] nodes=[new(FunctionalOpcode.InputX,FunctionalValueType.Scalar),new(FunctionalOpcode.InputY,FunctionalValueType.Scalar),
            new(FunctionalOpcode.Constant,FunctionalValueType.Scalar,immediate:.5f),new(FunctionalOpcode.Subtract,FunctionalValueType.Scalar,[0,2])];
        var expression=FunctionalExpression.CreateValidated(nodes,[],3,FunctionalValueType.Scalar,new(0,0,2,1),FunctionalSearchLimits.Conservative());
        var compiled=FunctionalExpressionCompiler.Compile(expression).Expression;
        var image=new FunctionalRasterizer().RasterizeMask(2,1,compiled,FunctionalApplication.Fill(new(1,2,3,255)),FunctionalCoveragePolicy.FixedFourSamples,new());
        Assert.Equal((byte)128,image.Pixels[3]); Assert.Equal((byte)0,image.Pixels[7]);
    }

    [Fact]
    public void CurveBudgetIsRejectedBeforePixelTraversal()
    {
        FunctionalNode[] nodes=[new(FunctionalOpcode.InputT,FunctionalValueType.Scalar),new(FunctionalOpcode.MakeVec2,FunctionalValueType.Vec2,[0,0])];
        var limits=new FunctionalSearchLimits(8,8,0,10);
        var expression=FunctionalExpression.CreateValidated(nodes,[],1,FunctionalValueType.Vec2,new(-100,-100,200,200),limits);
        var compiled=FunctionalExpressionCompiler.Compile(expression).Expression;
        Assert.Throws<InvalidOperationException>(()=>new FunctionalRasterizer().RasterizeCurve(8,8,compiled,FunctionalApplication.Stroke(new(1,2,3,255),1),
            FunctionalCoveragePolicy.BinaryPixelCenter,16,new()));
    }
}
