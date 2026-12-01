using Voluntro.BuildingBlocks.Application;

namespace Voluntro.BuildingBlocks.Infrastructure;

/// <summary>The default until Platform stores real activation settings: every module is enabled.</summary>
internal sealed class AllModulesEnabled : IModuleActivation
{
    public bool IsEnabled(string moduleKey) => true;
}
