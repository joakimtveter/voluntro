using Microsoft.EntityFrameworkCore;
using Voluntro.BuildingBlocks.Application;
using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Application;

/// <summary>
/// What Platform's handlers see of its DbContext (ADR-0010): its DbSets, and the module's outbox. Saving belongs to the
/// transaction decorator (ADR-0012).
/// </summary>
public interface IPlatformDbContext : IOutbox
{
    /// <summary>Holds at most one row: the Organization, once Setup has created it.</summary>
    DbSet<Organization> Organizations { get; }
}
