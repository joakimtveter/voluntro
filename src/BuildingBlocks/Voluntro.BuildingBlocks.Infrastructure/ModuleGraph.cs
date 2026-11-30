namespace Voluntro.BuildingBlocks.Infrastructure;

/// <summary>
/// The rules for how modules may depend on each other, checked by <see cref="ModuleServiceCollectionExtensions.AddModules"/>
/// once every module is added. Public so the rules can be tested on modules that are never registered: <c>AddModule</c>
/// allows one module per assembly, and a test assembly can't hold the several a graph needs.
/// </summary>
public static class ModuleGraph
{
    /// <summary>
    /// Throws when a module depends on a key no module has, a core module depends on an optional one, or the
    /// dependencies form a cycle. Every problem is listed in the one exception, with the modules it involves.
    /// </summary>
    /// <exception cref="InvalidOperationException">The module graph breaks at least one rule.</exception>
    public static void Validate(IReadOnlyCollection<IModule> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);

        var problems = Problems(modules);
        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "The modules' dependencies are invalid:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
        }
    }

    /// <summary>Every rule broken by <paramref name="modules"/>, one line each; empty when the graph is valid.</summary>
    private static List<string> Problems(IReadOnlyCollection<IModule> modules)
    {
        // AddModule has already rejected duplicate keys, so the keys are unique here.
        var byKey = modules.ToDictionary(module => module.Key, StringComparer.Ordinal);
        var problems = new List<string>();

        foreach (var module in modules.OrderBy(module => module.Key, StringComparer.Ordinal))
        {
            foreach (var dependency in module.DependsOn)
            {
                if (!byKey.TryGetValue(dependency, out var target))
                {
                    problems.Add($"- Module '{module.Key}' depends on '{dependency}', which is not a registered module.");
                }
                else if (module.IsCore && !target.IsCore)
                {
                    // A core module is always enabled, so it could never rely on an optional one being enabled too.
                    problems.Add($"- Core module '{module.Key}' depends on optional module '{dependency}'.");
                }
            }
        }

        problems.AddRange(Cycles(byKey).Select(cycle => $"- The dependencies form a cycle: {string.Join(" → ", cycle)}."));

        return problems;
    }

    /// <summary>
    /// The cycles found by a depth-first search, each as the keys along it with the first repeated at the end
    /// (<c>a → b → a</c>). Every edge is followed once, so a cycle is reported once; dependencies on unknown keys are
    /// skipped, they are reported on their own.
    /// </summary>
    private static List<List<string>> Cycles(Dictionary<string, IModule> byKey)
    {
        var cycles = new List<List<string>>();
        var finished = new HashSet<string>(StringComparer.Ordinal);
        var path = new List<string>();

        void Visit(string key)
        {
            path.Add(key);

            foreach (var dependency in byKey[key].DependsOn.Where(byKey.ContainsKey))
            {
                var onPath = path.IndexOf(dependency);
                if (onPath >= 0)
                {
                    cycles.Add([.. path[onPath..], dependency]);
                }
                else if (!finished.Contains(dependency))
                {
                    Visit(dependency);
                }
            }

            path.RemoveAt(path.Count - 1);
            finished.Add(key);
        }

        foreach (var key in byKey.Keys.Order(StringComparer.Ordinal))
        {
            if (!finished.Contains(key))
            {
                Visit(key);
            }
        }

        return cycles;
    }
}
