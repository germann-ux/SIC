namespace SIC.Functional.Contracts.Profiles;

public sealed record FunctionalSearchLimits
{
    public FunctionalSearchLimits(int maximumNodes, int maximumDepth, int maximumParameters, ulong maximumRenderWork)
    {
        if (maximumNodes is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumNodes));
        if (maximumDepth is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumDepth));
        if (maximumParameters is < 0 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumParameters));
        if (maximumRenderWork == 0) throw new ArgumentOutOfRangeException(nameof(maximumRenderWork));
        MaximumNodes = maximumNodes;
        MaximumDepth = maximumDepth;
        MaximumParameters = maximumParameters;
        MaximumRenderWork = maximumRenderWork;
    }

    public int MaximumNodes { get; }
    public int MaximumDepth { get; }
    public int MaximumParameters { get; }
    public ulong MaximumRenderWork { get; }

    public static FunctionalSearchLimits Conservative() => new(128, 32, 32, 50_000_000);
}
