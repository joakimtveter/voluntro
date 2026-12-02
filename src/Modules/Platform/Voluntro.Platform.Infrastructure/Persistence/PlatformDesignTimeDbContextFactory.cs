using Microsoft.EntityFrameworkCore;
using Voluntro.BuildingBlocks.Infrastructure.Persistence;

namespace Voluntro.Platform.Infrastructure.Persistence;

/// <summary>
/// For <c>dotnet ef</c>, which then needs no host:
/// <code>dotnet ef migrations add &lt;Name&gt; --project src/Modules/Platform/Voluntro.Platform.Infrastructure --output-dir Persistence/Migrations</code>
/// </summary>
public sealed class PlatformDesignTimeDbContextFactory : ModuleDesignTimeDbContextFactory<PlatformDbContext>
{
    protected override PlatformDbContext Create(DbContextOptions<PlatformDbContext> options) => new(options);
}
