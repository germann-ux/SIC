namespace SIC.Compiler.Pipeline;

internal sealed class SicLegacySynthesisPassAdapter(ISicSynthesisPass pass) : ISicCandidateSource
{
    public string Name => pass.Strategy;

    public SicCandidateSourceResult CreateCandidates(SicSynthesisContext context)
    {
        SicSynthesisPassResult result = pass.Synthesize(context.Raster);
        if (result.Applicable && result.Program is not null)
            return SicCandidateSourceResult.From([new(pass.Strategy, result.Program, result.EstimatedBytes)]);

        return SicCandidateSourceResult.NotApplicable(result.Reason ?? "Pass did not produce a candidate.");
    }
}
