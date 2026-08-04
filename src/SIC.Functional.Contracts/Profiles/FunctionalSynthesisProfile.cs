namespace SIC.Functional.Contracts.Profiles;

public enum FunctionalQualityMode : byte { Exact, BoundedLossy }

public sealed record FunctionalSynthesisProfile
{
    private FunctionalSynthesisProfile(FunctionalSearchLimits limits, FunctionalQualityMode qualityMode,
        byte maximumChannelError, double maximumDifferentPixelRatio, float quantizationStep,
        bool enableParametricCurves, FunctionalCostPolicy costPolicy)
    {
        Limits = limits;
        QualityMode = qualityMode;
        MaximumChannelError = maximumChannelError;
        MaximumDifferentPixelRatio = maximumDifferentPixelRatio;
        QuantizationStep = quantizationStep;
        EnableParametricCurves = enableParametricCurves;
        CostPolicy = costPolicy;
        NumericPolicy = FunctionalNumericPolicy.ReproducibleFloat32();
    }

    public FunctionalSearchLimits Limits { get; }
    public FunctionalQualityMode QualityMode { get; }
    public byte MaximumChannelError { get; }
    public double MaximumDifferentPixelRatio { get; }
    public float QuantizationStep { get; }
    public bool EnableParametricCurves { get; }
    public FunctionalCostPolicy CostPolicy { get; }
    public FunctionalNumericPolicy NumericPolicy { get; }

    public static FunctionalSynthesisProfile Create(FunctionalSearchLimits limits, FunctionalQualityMode qualityMode,
        byte maximumChannelError, double maximumDifferentPixelRatio, float quantizationStep = 1f / 256f,
        bool enableParametricCurves = true, FunctionalCostPolicy? costPolicy = null)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (maximumDifferentPixelRatio is < 0 or > 1 || !double.IsFinite(maximumDifferentPixelRatio))
            throw new ArgumentOutOfRangeException(nameof(maximumDifferentPixelRatio));
        if (!float.IsFinite(quantizationStep) || quantizationStep <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantizationStep));
        if (qualityMode == FunctionalQualityMode.Exact && (maximumChannelError != 0 || maximumDifferentPixelRatio != 0))
            throw new ArgumentException("Exact quality requires zero error limits.", nameof(qualityMode));
        return new(limits, qualityMode, maximumChannelError, maximumDifferentPixelRatio, quantizationStep,
            enableParametricCurves, costPolicy ?? FunctionalCostPolicy.LaboratoryV1());
    }

    public static FunctionalSynthesisProfile ConservativeExact() => Create(FunctionalSearchLimits.Conservative(), FunctionalQualityMode.Exact, 0, 0);
    public static FunctionalSynthesisProfile ConservativeLossy(byte maximumChannelError = 8, double maximumDifferentPixelRatio = 0.01) =>
        maximumDifferentPixelRatio is < 0 or > 1 || !double.IsFinite(maximumDifferentPixelRatio)
            ? throw new ArgumentOutOfRangeException(nameof(maximumDifferentPixelRatio))
            : Create(FunctionalSearchLimits.Conservative(), FunctionalQualityMode.BoundedLossy, maximumChannelError, maximumDifferentPixelRatio);
}
