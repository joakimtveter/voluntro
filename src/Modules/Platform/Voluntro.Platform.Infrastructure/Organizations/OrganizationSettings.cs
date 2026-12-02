using Microsoft.EntityFrameworkCore;
using Voluntro.Platform.Contracts;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.Platform.Infrastructure.Persistence;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.Infrastructure.Organizations;

/// <summary>
/// <see cref="IOrganizationSettings"/> over Platform's DbContext. A projection of its own, not shared with the GET: one
/// is a promise to other modules, the other belongs to the frontend, and each changes on its own terms.
/// </summary>
internal sealed class OrganizationSettings(PlatformDbContext db) : IOrganizationSettings
{
    public async Task<Result<OrganizationSettingsDto>> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await db.Organizations
            .AsNoTracking()
            .Select(o => new
            {
                o.Name,
                o.ShortName,
                o.Localization.DefaultLocale,
                o.Localization.EnabledLocales,
                o.Localization.TimeZone,
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (settings is null)
        {
            return OrganizationErrors.NotFound;
        }

        // ToCode() runs here, not in SQL: the database stores member names (Nb), other modules get codes (nb).
        return new OrganizationSettingsDto(
            settings.Name,
            settings.ShortName,
            settings.DefaultLocale.ToCode(),
            [.. settings.EnabledLocales.Select(locale => locale.ToCode())],
            settings.TimeZone);
    }
}
