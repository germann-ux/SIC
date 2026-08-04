namespace SIC.Functional.Contracts.Profiles;

public sealed record FunctionalSearchLimits
{
    public FunctionalSearchLimits(int maximumNodes, int maximumDepth, int maximumParameters, ulong maximumRenderWork,
        int maximumRegions = 16, int maximumFamiliesPerRegion = 5, int maximumCandidates = 128, int maximumIterations = 256,
        int maximumCompositionDepth = 3, ulong maximumCompileWork = 1_000_000)
    {
        if (maximumNodes is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumNodes));
        if (maximumDepth is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumDepth));
        if (maximumParameters is < 0 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumParameters));
        if (maximumRenderWork == 0) throw new ArgumentOutOfRangeException(nameof(maximumRenderWork));
        if (maximumCompileWork == 0) throw new ArgumentOutOfRangeException(nameof(maximumCompileWork));
        if (maximumRegions <= 0) throw new ArgumentOutOfRangeException(nameof(maximumRegions));
        if (maximumFamiliesPerRegion <= 0) throw new ArgumentOutOfRangeException(nameof(maximumFamiliesPerRegion));
        if (maximumCandidates <= 0) throw new ArgumentOutOfRangeException(nameof(maximumCandidates));
        if (maximumIterations <= 0) throw new ArgumentOutOfRangeException(nameof(maximumIterations));
        if (maximumCompositionDepth is < 1 or > 8) throw new ArgumentOutOfRangeException(nameof(maximumCompositionDepth));
        MaximumNodes = maximumNodes;
        MaximumDepth = maximumDepth;
        MaximumParameters = maximumParameters;
        MaximumRenderWork = maximumRenderWork;
        MaximumCompileWork = maximumCompileWork;
        MaximumRegions = maximumRegions;
        MaximumFamiliesPerRegion = maximumFamiliesPerRegion;
        MaximumCandidates = maximumCandidates;
        MaximumIterations = maximumIterations;
        MaximumCompositionDepth = maximumCompositionDepth;
    }

    public int MaximumNodes { get; }
    public int MaximumDepth { get; }
    public int MaximumParameters { get; }
    public ulong MaximumRenderWork { get; }
    public ulong MaximumCompileWork { get; }
    public int MaximumRegions { get; }
    public int MaximumFamiliesPerRegion { get; }
    public int MaximumCandidates { get; }
    public int MaximumIterations { get; }
    public int MaximumCompositionDepth { get; }

    public static FunctionalSearchLimits Conservative() => new(128, 32, 32, 50_000_000);
}
