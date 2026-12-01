namespace Voluntro.ArchitectureTests;

/// <summary>An <c>IModule</c> implementation: the assembly that declares it and its full type name.</summary>
public sealed record ModuleType(string Assembly, string TypeName);

/// <summary>
/// The rules for <c>ModuleList.All</c>, as pure functions over made-up declarations, like the layering rules: they are
/// proven to fire before any real module exists. Every module is listed, and the list holds nothing else.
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

    /// <summary>
    /// One line per entry in <paramref name="listed"/> that doesn't belong there, sorted: a type outside a module's
    /// Infrastructure assembly (a test-only module, say, which would then run in production), or a module listed
    /// more than once.
    /// </summary>
    public static IReadOnlyList<string> UnexpectedEntries(IReadOnlyCollection<ModuleType> listed)
    {
        ArgumentNullException.ThrowIfNull(listed);

        var outsideModules = listed
            .Where(module => AssemblyClassifier.Classify(module.Assembly) is not ModuleAssembly { Layer: Layer.Infrastructure })
            .Distinct()
            .Select(module => $"{module.TypeName} ({module.Assembly}) is in ModuleList.All but not in a module's Infrastructure assembly.");

        var repeated = listed
            .GroupBy(module => module)
            .Where(entries => entries.Count() > 1)
            .Select(entries => $"{entries.Key.TypeName} ({entries.Key.Assembly}) is in ModuleList.All {entries.Count()} times.");

        return outsideModules.Concat(repeated).Order(StringComparer.Ordinal).ToList();
    }
}
