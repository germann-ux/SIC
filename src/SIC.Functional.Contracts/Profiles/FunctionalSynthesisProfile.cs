namespace SIC.Functional.Contracts.Profiles;

public enum FunctionalQualityMode : byte { Exact, BoundedLossy }

public sealed record FunctionalSynthesisProfile
{
    private FunctionalSynthesisProfile(FunctionalSearchLimits limits, FunctionalQualityMode qualityMode,
        byte maximumChannelError, double maximumDifferentPixelRatio, float quantizationStep)
    {
        Limits = limits;
        QualityMode = qualityMode;
        MaximumChannelError = maximumChannelError;
        MaximumDifferentPixelRatio = maximumDifferentPixelRatio;
        QuantizationStep = quantizationStep;
        NumericPolicy = FunctionalNumericPolicy.ReproducibleFloat32();
    }

    public FunctionalSearchLimits Limits { get; }
    public FunctionalQualityMode QualityMode { get; }
    public byte MaximumChannelError { get; }
    public double MaximumDifferentPixelRatio { get; }
    public float QuantizationStep { get; }
    public FunctionalNumericPolicy NumericPolicy { get; }

    public static FunctionalSynthesisProfile ConservativeExact() => new(FunctionalSearchLimits.Conservative(), FunctionalQualityMode.Exact, 0, 0, 1f / 256f);
    public static FunctionalSynthesisProfile ConservativeLossy(byte maximumChannelError = 8, double maximumDifferentPixelRatio = 0.01) =>
        maximumDifferentPixelRatio is < 0 or > 1 || !double.IsFinite(maximumDifferentPixelRatio)
            ? throw new ArgumentOutOfRangeException(nameof(maximumDifferentPixelRatio))
            : new(FunctionalSearchLimits.Conservative(), FunctionalQualityMode.BoundedLossy, maximumChannelError, maximumDifferentPixelRatio, 1f / 256f);
}
