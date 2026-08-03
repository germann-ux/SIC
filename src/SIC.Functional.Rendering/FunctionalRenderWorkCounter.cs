namespace SIC.Functional.Rendering;

public sealed class FunctionalRenderWorkCounter
{
    public ulong DynamicUnits { get; private set; }
    public int EvaluatedSamples { get; private set; }
    public int EvaluatedNodes { get; private set; }

    internal void Charge(int nodes)
    {
        DynamicUnits = checked(DynamicUnits + (ulong)nodes);
        EvaluatedSamples = checked(EvaluatedSamples + 1);
        EvaluatedNodes = checked(EvaluatedNodes + nodes);
    }
}
