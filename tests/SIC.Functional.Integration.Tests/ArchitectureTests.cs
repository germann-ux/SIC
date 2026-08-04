namespace SIC.Functional.Integration.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void StableAssembliesDoNotReferenceFunctionalExperiment()
    {
        string[] stable = ["SIC.Contracts", "SIC.Rendering", "SIC.Runtime", "SIC.Format", "SIC.Validation",
            "SIC.Compiler", "SIC.Selection", "SIC.Cli", "SIC.Benchmarking"];
        foreach (string name in stable)
        {
            var assembly = System.Reflection.Assembly.Load(new System.Reflection.AssemblyName(name));
            Assert.Equal(name, assembly.GetName().Name);
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference => reference.Name!.StartsWith("SIC.Functional.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void PublicFunctionalSurfaceDoesNotExposeFSharpRepresentationTypesOrConstructibleHandles()
    {
        var assemblies = new[] { typeof(SIC.Functional.Contracts.Expressions.FunctionalExpression).Assembly,
            typeof(SIC.Functional.Core.CompiledFunctionalExpression).Assembly };
        foreach (var type in assemblies.SelectMany(assembly => assembly.GetExportedTypes()))
            foreach (var member in type.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static))
            {
                Type? exposed = member switch
                {
                    System.Reflection.MethodInfo method => method.ReturnType,
                    System.Reflection.PropertyInfo property => property.PropertyType,
                    System.Reflection.FieldInfo field => field.FieldType,
                    _ => null
                };
                Assert.False(exposed?.Namespace?.StartsWith("Microsoft.FSharp", StringComparison.Ordinal) == true, $"{type.FullName}.{member.Name}");
            }
        Assert.Empty(typeof(SIC.Functional.Core.CompiledFunctionalExpression).GetConstructors());
    }

    [Fact]
    public void SerialFunctionalProjectsRemainAbsentWhileAdrGateIsClosed()
    {
        string repository = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", ".."));
        Assert.False(Directory.Exists(Path.Combine(repository, "src", "SIC.Functional.Format")));
        Assert.False(Directory.Exists(Path.Combine(repository, "src", "SIC.Functional.Validation")));
        Assert.False(Directory.Exists(Path.Combine(repository, "src", "SIC.Functional.Runtime")));
    }
}
