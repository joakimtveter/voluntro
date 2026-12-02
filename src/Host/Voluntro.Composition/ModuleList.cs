using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Platform.Infrastructure;

namespace Voluntro.Composition;

/// <summary>
/// Every module of the application, in registration order (which is also the order their migrations run in). Both
/// hosts call <c>builder.AddModules(ModuleList.All)</c>, so a module can't be registered in the API and miss its tables,
/// or the other way round. The architecture tests fail when a module under <c>src/Modules</c> isn't listed here.
/// </summary>
public static class ModuleList
{
    /// <summary>
    /// New instances on every call: each host, and each in-memory API a test starts, gets modules of its own.
    /// Identity, Membership, ... are added as they are built.
    /// </summary>
    public static IReadOnlyList<IModule> All =>
    [
        new PlatformModule(),
    ];
}
