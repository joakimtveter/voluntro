using Microsoft.EntityFrameworkCore;
using Voluntro.BuildingBlocks.Infrastructure.Persistence;
using Voluntro.Platform.Application;
using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Infrastructure.Persistence;

/// <summary>
/// Platform's DbContext, in the <c>platform</c> schema. Naming, IDs, enums as text, <c>Version</c> on <c>xmin</c> and
/// the outbox come from <see cref="ModuleDbContext"/>; the module only names its schema and applies its configurations.
/// </summary>
public sealed class PlatformDbContext(DbContextOptions<PlatformDbContext> options) : ModuleDbContext(options), IPlatformDbContext
{
    public DbSet<Organization> Organizations => Set<Organization>();

    protected override string Schema => PlatformModule.ModuleKey;

    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlatformDbContext).Assembly);
}
