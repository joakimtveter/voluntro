namespace Voluntro.BuildingBlocks.Infrastructure;

/// <summary>
/// The rules for how modules may depend on each other, checked by <see cref="ModuleServiceCollectionExtensions.AddModules"/>
/// once every module is added. Public so the rules can be tested on modules that are never registered: <c>AddModule</c>
/// allows one module per assembly, and a test assembly can't hold the several a graph needs.
/// </summary>
public static class ModuleGraph
{
    /// <summary>
    /// Throws when a module has no key or shares its key with another, depends on a key no module has, a core module
    /// depends on an optional one, or the dependencies form a cycle. Every problem is listed in the one exception,
    /// with the modules it involves.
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
        var problems = new List<string>();

        // AddModule already rejects these, but Validate is public: they are reported like any other problem rather
        // than surfacing as ToDictionary's ArgumentException.
        problems.AddRange(modules
            .Where(module => module.Key is null)
            .Select(module => $"- Module {module.GetType().FullName} has no key."));

        var keyed = modules.Where(module => module.Key is not null).ToList();

        problems.AddRange(keyed
            .GroupBy(module => module.Key, StringComparer.Ordinal)
            .Where(shared => shared.Count() > 1)
            .OrderBy(shared => shared.Key, StringComparer.Ordinal)
            .Select(shared =>
                $"- {shared.Count()} modules have the key '{shared.Key}': " +
                $"{string.Join(", ", shared.Select(module => module.GetType().FullName))}."));

        // With a key shared, the dependencies are checked for the first module that has it.
        var byKey = keyed
            .DistinctBy(module => module.Key, StringComparer.Ordinal)
            .ToDictionary(module => module.Key, StringComparer.Ordinal);

        foreach (var module in byKey.Values.OrderBy(module => module.Key, StringComparer.Ordinal))
        {
            // A key listed twice is one dependency, reported once.
            foreach (var dependency in module.DependsOn.Distinct(StringComparer.Ordinal))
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

        problems.AddRange(Cycles(byKey));

        return problems;
    }

    /// <summary>
    /// One line per group of modules that depend on each other in a cycle, listing the dependencies inside the group:
    /// one of them has to go. Every module on any cycle is in exactly one group, so no cycle is hidden behind another.
    /// </summary>
    private static IEnumerable<string> Cycles(Dictionary<string, IModule> byKey)
    {
        foreach (var members in StronglyConnectedComponents(byKey).OrderBy(members => members[0], StringComparer.Ordinal))
        {
            var edges = members
                .SelectMany(from => Dependencies(byKey[from], byKey)
                    .Where(members.Contains)
                    .Select(to => $"{from} → {to}"))
                .ToList();

            // A module alone is a cycle only when it depends on itself.
            if (edges.Count == 0)
            {
                continue;
            }

            var who = members.Count == 1
                ? $"Module '{members[0]}' depends on itself"
                : $"Modules {string.Join(", ", members.Select(key => $"'{key}'"))} depend on each other in a cycle";

            yield return $"- {who}: {string.Join(", ", edges)}.";
        }
    }

    /// <summary>
    /// Tarjan's algorithm: the strongly connected components, each the modules that can all reach each other, with
    /// their keys sorted. A module stays on the stack after its visit until its whole component is found, so a later
    /// edge into it still counts towards the cycle; a module off the stack is in a finished component, which can't
    /// reach back into the search, so it is skipped.
    /// </summary>
    private static List<List<string>> StronglyConnectedComponents(Dictionary<string, IModule> byKey)
    {
        var components = new List<List<string>>();
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        var lowLink = new Dictionary<string, int>(StringComparer.Ordinal);
        var stack = new Stack<string>();
        var onStack = new HashSet<string>(StringComparer.Ordinal);

        void Visit(string key)
        {
            // The order the search reached the module in; lowLink is the smallest such order it can reach back to.
            var order = index.Count;
            index[key] = order;
            lowLink[key] = order;
            stack.Push(key);
            onStack.Add(key);

            foreach (var dependency in Dependencies(byKey[key], byKey))
            {
                if (!index.TryGetValue(dependency, out var dependencyOrder))
                {
                    Visit(dependency);
                    lowLink[key] = Math.Min(lowLink[key], lowLink[dependency]);
                }
                else if (onStack.Contains(dependency))
                {
                    lowLink[key] = Math.Min(lowLink[key], dependencyOrder);
                }
            }

            // Nothing above this module is reachable: it and everything pushed after it form one component.
            if (lowLink[key] == order)
            {
                var component = new List<string>();
                string member;
                do
                {
                    member = stack.Pop();
                    onStack.Remove(member);
                    component.Add(member);
                }
                while (!string.Equals(member, key, StringComparison.Ordinal));

                component.Sort(StringComparer.Ordinal);
                components.Add(component);
            }
        }

        foreach (var key in byKey.Keys.Order(StringComparer.Ordinal))
        {
            if (!index.ContainsKey(key))
            {
                Visit(key);
            }
        }

        return components;
    }

    /// <summary>
    /// The registered modules <paramref name="module"/> depends on, each once and sorted. Unknown keys are left out:
    /// they are reported on their own.
    /// </summary>
    private static IEnumerable<string> Dependencies(IModule module, Dictionary<string, IModule> byKey) =>
        module.DependsOn.Where(byKey.ContainsKey).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
}
