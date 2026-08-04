namespace SIC.Functional.Contracts.Profiles;

public enum FunctionalSubnormalPolicy : byte { Preserve }
public enum FunctionalNonFinitePolicy : byte { Reject }

public sealed record FunctionalNumericPolicy
{
    private FunctionalNumericPolicy() { }
    public string Precision => "IEEE-754 binary32";
    public MidpointRounding ParameterRounding => MidpointRounding.ToEven;
    public FunctionalSubnormalPolicy Subnormals => FunctionalSubnormalPolicy.Preserve;
    public FunctionalNonFinitePolicy NonFiniteResults => FunctionalNonFinitePolicy.Reject;
    public bool NormalizeSignedZero => true;
    public bool SdfBoundaryIsInclusive => true;
    public static FunctionalNumericPolicy ReproducibleFloat32() => new();
}
