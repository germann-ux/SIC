using SIC.Contracts.Models;
using SIC.Core.FSharp;

namespace SIC.Runtime;

public sealed class SicProgramNormalizer
{
    public SicProgram Normalize(SicProgram program)
    {
        return SemanticProgramNormalizer.Normalize(program);
    }
}
