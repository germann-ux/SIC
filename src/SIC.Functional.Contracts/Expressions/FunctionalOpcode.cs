namespace SIC.Functional.Contracts.Expressions;

public enum FunctionalOpcode : byte
{
    Constant,
    InputX,
    InputY,
    Parameter,
    Add,
    Subtract,
    Multiply,
    Minimum,
    Maximum,
    Absolute,
    CircleSdf,
    RectangleSdf,
    SegmentSdf
}

public enum FunctionalValueType : byte
{
    Scalar
}
