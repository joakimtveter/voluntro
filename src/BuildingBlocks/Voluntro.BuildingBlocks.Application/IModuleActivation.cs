namespace Voluntro.BuildingBlocks.Application;

/// <summary>
/// Says whether a module is enabled. The single authority: an implementation reports core modules as enabled itself.
/// Called on every request to a module's endpoint, so it reads an in-memory cache and is synchronous.
/// </summary>
/// <remarks>
/// Here rather than in BuildingBlocks.Infrastructure so a module's Application layer can ask too (Identity hides
/// disabled modules' permissions). Platform implements it; until then every module is enabled.
/// </remarks>
public interface IModuleActivation
{
    bool IsEnabled(string moduleKey);
}
