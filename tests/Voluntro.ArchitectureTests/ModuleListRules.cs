namespace Voluntro.ArchitectureTests;

/// <summary>An <c>IModule</c> implementation: the assembly that declares it and its full type name.</summary>
public sealed record ModuleType(string Assembly, string TypeName);

/// <summary>
/// The rule that every module is in <c>ModuleList.All</c>, as a pure function over made-up declarations, like the
/// layering rules: it is proven to fire before any real module exists.
/// </summary>
public static class ModuleListRules
{
    /// <summary>
    /// One line per <c>IModule</c> declared in a module's Infrastructure assembly but missing from
    /// <paramref name="listed"/>, sorted. Such a module would be registered by neither host: no endpoints, no tables.
    /// <c>IModule</c>s anywhere else (test-only modules) are not judged.
    /// </summary>
    public static IReadOnlyList<string> UnlistedModules(
        IReadOnlyCollection<ModuleType> declared,
        IReadOnlyCollection<ModuleType> listed)
    {
        ArgumentNullException.ThrowIfNull(declared);
        ArgumentNullException.ThrowIfNull(listed);

        return declared
            .Where(module => AssemblyClassifier.Classify(module.Assembly) is ModuleAssembly { Layer: Layer.Infrastructure })
            .Except(listed)
            .Select(module => $"{module.TypeName} ({module.Assembly}) is not in ModuleList.All.")
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}
