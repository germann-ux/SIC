namespace SIC.Functional.Contracts.Expressions;

public enum FunctionalOpcode : byte
{
    Constant,
    InputX,
    InputY,
    InputT,
    Parameter,
    Add,
    Subtract,
    Multiply,
    Minimum,
    Maximum,
    Absolute,
    CircleSdf,
    RectangleSdf,
    SegmentSdf,
    MakeVec2
}

public enum FunctionalValueType : byte { Scalar, Vec2 }
