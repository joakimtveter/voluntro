using System.Reflection;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Composition;

namespace Voluntro.ArchitectureTests;

/// <summary>
/// The modules the solution declares and the ones <see cref="ModuleList.All"/> lists. Needs the assemblies loaded:
/// whether a type implements <see cref="IModule"/> isn't something the reference graph knows.
/// </summary>
public static class SolutionModules
{
    /// <summary>Every <see cref="IModule"/> declared in the solution's scanned Voluntro assemblies.</summary>
    public static IReadOnlyList<ModuleType> Declared =>
        SolutionAssemblies.Graph.Keys
            .Select(name => Assembly.Load(new AssemblyName(name)))
            .SelectMany(DeclaredIn)
            .ToList();

    /// <summary>The modules both hosts register.</summary>
    public static IReadOnlyList<ModuleType> Listed =>
        ModuleList.All.Select(module => Describe(module.GetType())).ToList();

    /// <summary>The <see cref="IModule"/> implementations in one assembly; abstract ones are never registered.</summary>
    public static IEnumerable<ModuleType> DeclaredIn(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsGenericTypeDefinition: false }
                && typeof(IModule).IsAssignableFrom(type))
            .Select(Describe);
    }

    private static ModuleType Describe(Type type) => new(type.Assembly.GetName().Name!, type.FullName!);
}
