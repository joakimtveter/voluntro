using System.Reflection;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Composition;

namespace Voluntro.ArchitectureTests;

/// <summary>
/// The modules the solution declares and the ones <see cref="ModuleList.All"/> lists. Needs the assemblies loaded:
/// whether a type implements <see cref="IModule"/> isn't something the reference graph knows. The one place the
/// architecture tests find <see cref="IModule"/> types.
/// </summary>
public static class SolutionModules
{
    private static readonly Lazy<IReadOnlyList<Type>> _declaredTypes = new(LoadDeclaredTypes);

    /// <summary>
    /// Every <see cref="IModule"/> type declared in a module's Infrastructure assembly, found once per test run. No
    /// other assembly is loaded: an <see cref="IModule"/> anywhere else isn't a module the rules judge.
    /// </summary>
    public static IReadOnlyList<Type> DeclaredTypes => _declaredTypes.Value;

    /// <summary><see cref="DeclaredTypes"/>, described for the rules.</summary>
    public static IReadOnlyList<ModuleType> Declared => DeclaredTypes.Select(Describe).ToList();

    /// <summary>The modules both hosts register.</summary>
    public static IReadOnlyList<ModuleType> Listed =>
        ModuleList.All.Select(module => Describe(module.GetType())).ToList();

    /// <summary>The <see cref="IModule"/> implementations in one assembly; abstract ones are never registered.</summary>
    public static IEnumerable<Type> DeclaredIn(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsGenericTypeDefinition: false }
                && typeof(IModule).IsAssignableFrom(type));
    }

    public static ModuleType Describe(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return new(type.Assembly.GetName().Name!, type.FullName!);
    }

    private static List<Type> LoadDeclaredTypes() =>
        SolutionAssemblies.Graph.Keys
            .Where(name => AssemblyClassifier.Classify(name) is ModuleAssembly { Layer: Layer.Infrastructure })
            .Order(StringComparer.Ordinal)
            .Select(name => Assembly.Load(new AssemblyName(name)))
            .SelectMany(DeclaredIn)
            .ToList();
}
