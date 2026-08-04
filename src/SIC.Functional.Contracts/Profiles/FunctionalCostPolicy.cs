namespace SIC.Functional.Contracts.Profiles;

public sealed record FunctionalCostPolicy
{
    public FunctionalCostPolicy(string version, double lambdaSize, double lambdaError, double lambdaRender,
        double lambdaComplexity, double lambdaNumericalRisk)
    {
        if (string.IsNullOrWhiteSpace(version)) throw new ArgumentException("A policy version is required.", nameof(version));
        double[] weights = [lambdaSize, lambdaError, lambdaRender, lambdaComplexity, lambdaNumericalRisk];
        if (weights.Any(weight => !double.IsFinite(weight) || weight < 0))
            throw new ArgumentOutOfRangeException(nameof(lambdaSize), "Cost weights must be finite and non-negative.");
        if (weights.All(weight => weight == 0))
            throw new ArgumentException("At least one cost weight must be positive.", nameof(lambdaSize));

        Version = version;
        LambdaSize = lambdaSize;
        LambdaError = lambdaError;
        LambdaRender = lambdaRender;
        LambdaComplexity = lambdaComplexity;
        LambdaNumericalRisk = lambdaNumericalRisk;
    }

    public string Version { get; }
    public double LambdaSize { get; }
    public double LambdaError { get; }
    public double LambdaRender { get; }
    public double LambdaComplexity { get; }
    public double LambdaNumericalRisk { get; }

    public static FunctionalCostPolicy LaboratoryV1() => new("functional-cost-v1", 1, 8, 1, 0.5, 2);
}
