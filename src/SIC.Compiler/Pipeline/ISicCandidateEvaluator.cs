namespace SIC.Compiler.Pipeline;

public interface ISicCandidateEvaluator
{
    SicCandidateEvaluation Evaluate(
        SicCandidateProposal proposal,
        SicSynthesisContext context,
        TimeSpan synthesisElapsed);
}
