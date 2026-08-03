namespace SIC.Functional.Integration.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void StableAssembliesDoNotReferenceFunctionalExperiment()
    {
        string[] stable = ["SIC.Contracts", "SIC.Rendering", "SIC.Runtime", "SIC.Format", "SIC.Validation"];
        foreach (string name in stable)
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(candidate => candidate.GetName().Name == name);
            if (assembly is null) continue;
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference => reference.Name!.StartsWith("SIC.Functional.", StringComparison.Ordinal));
        }
    }
}
