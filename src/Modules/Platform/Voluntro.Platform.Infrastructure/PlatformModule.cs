using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Voluntro.BuildingBlocks.Application;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.BuildingBlocks.Infrastructure.Persistence;
using Voluntro.Platform.Application;
using Voluntro.Platform.Application.Organizations;
using Voluntro.Platform.Contracts;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.Platform.Infrastructure.Organizations;
using Voluntro.Platform.Infrastructure.Persistence;

namespace Voluntro.Platform.Infrastructure;

/// <summary>
/// The Platform module: the Organization (its profile and localization) and, later, which Optional modules are
/// enabled. Core, so it is always enabled, and it depends on no other module: every other module may depend on it.
/// </summary>
public sealed class PlatformModule : IModule
{
    /// <summary>The module's key: its database schema, the first segment of its error codes and of its routes.</summary>
    public const string ModuleKey = "platform";

    public string Key => ModuleKey;

    public bool IsCore => true;

    public IReadOnlyList<string> DependsOn => [];

    public void Register(IServiceCollection services, IConfiguration config)
    {
        services.AddModuleDbContext<PlatformDbContext>();
        services.AddScoped<IPlatformDbContext>(provider => provider.GetRequiredService<PlatformDbContext>());

        services.AddScoped<IQueryHandler<GetOrganization, OrganizationDto>, GetOrganizationHandler>();
        services.AddScoped<IOrganizationSettings, OrganizationSettings>();

        services.AddHandlers<PlatformDbContext>()
            .AddValidated<CreateOrganization, OrganizationId, CreateOrganizationHandler, CreateOrganizationValidator>();
    }
}
