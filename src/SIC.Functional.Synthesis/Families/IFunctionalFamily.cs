using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Synthesis.Analysis;

namespace SIC.Functional.Synthesis.Families;

public sealed class FunctionalFitContext
{
    public FunctionalFitContext(FunctionalRegion region, FunctionalRasterSnapshot source,
        FunctionalSynthesisProfile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(profile);
        Region = region;
        Source = source;
        Profile = profile;
        CancellationToken = cancellationToken;
        Contour = FunctionalContourExtractor.Extract(region);
        Moments = FunctionalRegionMoments.Calculate(region);
        IterationBudget = profile.Limits.MaximumIterations;
    }

    public FunctionalRegion Region { get; }
    public FunctionalRasterSnapshot Source { get; }
    public FunctionalSynthesisProfile Profile { get; }
    public CancellationToken CancellationToken { get; }
    public IReadOnlyList<FunctionalContourPoint> Contour { get; }
    public FunctionalRegionMoments Moments { get; }
    public int IterationBudget { get; }
}

public sealed record FunctionalFitProposal(FunctionalExpression Expression, FunctionalApplicationMode ApplicationMode,
    float StrokeWidth = 0, int CurveSubdivisions = 1)
{
    public static FunctionalFitProposal Mask(FunctionalExpression expression) =>
        new(expression, FunctionalApplicationMode.FillMask);

    public static FunctionalFitProposal Curve(FunctionalExpression expression, float strokeWidth, int subdivisions = 1) =>
        new(expression, FunctionalApplicationMode.StrokeCurve, strokeWidth, subdivisions);
}

public sealed record FunctionalFitResult(IReadOnlyList<FunctionalFitProposal> Proposals, int Iterations,
    IReadOnlyList<string> RejectionReasons)
{
    public IReadOnlyList<FunctionalExpression> Expressions => Proposals.Select(proposal => proposal.Expression).ToArray();
}

public interface IFunctionalFamily
{
    string Name { get; }
    FunctionalFitResult Fit(FunctionalFitContext context);
}
