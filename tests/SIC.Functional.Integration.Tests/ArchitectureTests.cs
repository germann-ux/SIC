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

    [Fact]
    public void PublicFunctionalSurfaceDoesNotExposeFSharpRepresentationTypesOrConstructibleHandles()
    {
        var assemblies = new[] { typeof(SIC.Functional.Contracts.Expressions.FunctionalExpression).Assembly,
            typeof(SIC.Functional.Core.CompiledFunctionalExpression).Assembly };
        foreach (var type in assemblies.SelectMany(assembly => assembly.GetExportedTypes()))
        foreach (var member in type.GetMembers(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static))
        {
            Type? exposed = member switch { System.Reflection.MethodInfo method => method.ReturnType,
                System.Reflection.PropertyInfo property => property.PropertyType, System.Reflection.FieldInfo field => field.FieldType, _ => null };
            Assert.False(exposed?.Namespace?.StartsWith("Microsoft.FSharp", StringComparison.Ordinal) == true, $"{type.FullName}.{member.Name}");
        }
        Assert.Empty(typeof(SIC.Functional.Core.CompiledFunctionalExpression).GetConstructors());
    }
}
