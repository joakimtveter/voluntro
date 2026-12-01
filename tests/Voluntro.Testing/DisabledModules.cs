using Voluntro.BuildingBlocks.Application;

namespace Voluntro.Testing;

/// <summary>
/// An activation source that reports the given modules as disabled and every other module as enabled. With no keys,
/// every module is enabled: <see cref="VoluntroApiFactory"/>'s default.
/// </summary>
/// <example>
/// <code>
/// api.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
///     services.AddSingleton&lt;IModuleActivation&gt;(new DisabledModules("sample"))));
/// </code>
/// </example>
public sealed class DisabledModules(params string[] disabledKeys) : IModuleActivation
{
    public bool IsEnabled(string moduleKey) => !disabledKeys.Contains(moduleKey, StringComparer.Ordinal);
}
