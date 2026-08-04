using SIC.Functional.Contracts.Expressions;
using SIC.Functional.Contracts.Geometry;
using SIC.Functional.Contracts.Profiles;
using SIC.Functional.Synthesis.Analysis;

namespace SIC.Functional.Synthesis.Families;

public sealed record FunctionalFitContext(FunctionalRegion Region, FunctionalRasterSnapshot Source,
    FunctionalSynthesisProfile Profile, CancellationToken CancellationToken);

public sealed record FunctionalFitResult(IReadOnlyList<FunctionalExpression> Expressions, int Iterations,
    IReadOnlyList<string> RejectionReasons);

public interface IFunctionalFamily
{
    string Name { get; }
    FunctionalFitResult Fit(FunctionalFitContext context);
}
