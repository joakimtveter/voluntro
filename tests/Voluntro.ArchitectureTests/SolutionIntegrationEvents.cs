using System.Reflection;
using Voluntro.BuildingBlocks.Contracts;
using Voluntro.BuildingBlocks.Infrastructure;

namespace Voluntro.ArchitectureTests;

/// <summary>
/// The integration events and module keys in the solution's assemblies. Unlike the reference graph, this needs the
/// assemblies loaded: an event's name is the value of a static property, and a module's key the value of an instance
/// property, which metadata alone can't give.
/// </summary>
public static class SolutionIntegrationEvents
{
    private static readonly MethodInfo _eventTypeOf =
        typeof(SolutionIntegrationEvents).GetMethod(nameof(EventTypeOf), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>Every integration event declared in the solution's Voluntro assemblies.</summary>
    public static IReadOnlyList<DeclaredEvent> Events =>
        SolutionAssemblies.Graph.Keys.Select(Load).SelectMany(Declared).ToList();

    /// <summary>Module name → <c>IModule.Key</c>, from each module's Infrastructure assembly.</summary>
    /// <remarks>Only modules with a parameterless constructor: the key is read from an instance.</remarks>
    public static IReadOnlyDictionary<string, string> ModuleKeys =>
        SolutionModules.DeclaredTypes
            .Where(type => type.GetConstructor(Type.EmptyTypes) is not null)
            .ToDictionary(
                type => ((ModuleAssembly)AssemblyClassifier.Classify(type.Assembly.GetName().Name!)).Module,
                type => ((IModule)Activator.CreateInstance(type)!).Key);

    /// <summary>The integration events declared in one assembly, with the names they declare.</summary>
    public static IEnumerable<DeclaredEvent> Declared(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsGenericTypeDefinition: false }
                && typeof(IIntegrationEvent).IsAssignableFrom(type))
            .Select(type => new DeclaredEvent(
                assembly.GetName().Name!,
                type.FullName!,
                (string)_eventTypeOf.MakeGenericMethod(type).Invoke(null, null)!));
    }

    private static Assembly Load(string name) => Assembly.Load(new AssemblyName(name));

    // Reads the static abstract member the way the compiler does, so an explicit implementation works too.
    private static string EventTypeOf<TEvent>()
        where TEvent : IIntegrationEvent =>
        TEvent.EventType;
}
