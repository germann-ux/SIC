namespace SIC.Functional.Synthesis.Composition;

public sealed class FunctionalCandidatePruner
{
    private readonly HashSet<string> _hashes = new(StringComparer.Ordinal);
    public bool TryAccept(string structuralHash) => _hashes.Add(structuralHash ?? throw new ArgumentNullException(nameof(structuralHash)));
    public int UniqueCount => _hashes.Count;
}
