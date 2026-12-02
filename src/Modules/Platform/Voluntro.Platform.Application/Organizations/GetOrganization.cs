using Microsoft.EntityFrameworkCore;
using Voluntro.BuildingBlocks.Application;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.Application.Organizations;

/// <summary>The Organization, or NotFound before Setup has created it (the frontend reads that as "not set up").</summary>
public sealed record GetOrganization;

/// <summary>Projects straight from EF to the DTO, untracked, without loading the aggregate (ADR-0010).</summary>
public sealed class GetOrganizationHandler(IPlatformDbContext db) : IQueryHandler<GetOrganization, OrganizationDto>
{
    public async Task<Result<OrganizationDto>> HandleAsync(GetOrganization query, CancellationToken cancellationToken)
    {
        var organization = await db.Organizations
            .AsNoTracking()
            .Select(o => new OrganizationDto(
                o.Id.Value,
                new OrganizationProfileDto(
                    o.Name,
                    o.ShortName,
                    o.OrganizationNumber == null ? null : o.OrganizationNumber.Value,
                    new ContactDetailsDto(
                        o.ContactDetails.Email == null ? null : o.ContactDetails.Email.Value,
                        o.ContactDetails.Phone == null ? null : o.ContactDetails.Phone.Value),
                    o.Website == null ? null : o.Website.Value,
                    o.Address == null
                        ? null
                        : new AddressDto(o.Address.CareOf, o.Address.Street, o.Address.PostalCode, o.Address.City)),
                new LocalizationDto(o.Localization.DefaultLocale, o.Localization.EnabledLocales, o.Localization.TimeZone),
                o.Country,
                o.Currency,
                o.Version))
            .SingleOrDefaultAsync(cancellationToken);

        return organization is null ? OrganizationErrors.NotFound : organization;
    }
}

/// <summary>
/// The Organization as <c>GET /api/platform/organization</c> returns it. <see cref="Version"/> is what an update will
/// have to send back. Missing optional values are left out of the JSON.
/// </summary>
public sealed record OrganizationDto(
    Guid Id,
    OrganizationProfileDto Profile,
    LocalizationDto Localization,
    string Country,
    string Currency,
    uint Version);

/// <summary>The Organization profile; also the body of the profile update (#28), with <c>version</c>.</summary>
public sealed record OrganizationProfileDto(
    string Name,
    string? ShortName,
    string? OrganizationNumber,
    ContactDetailsDto ContactDetails,
    string? Website,
    AddressDto? Address);

/// <summary>Always present, <c>{}</c> when there are none, as on the Organization.</summary>
public sealed record ContactDetailsDto(string? Email, string? Phone);

public sealed record AddressDto(string? CareOf, string? Street, string PostalCode, string City);

/// <summary>
/// Languages and time zone; also the body of the localization update (#28), with <c>version</c>. The <see cref="Locale"/>
/// enum, not strings, so the OpenAPI document lists the supported locales.
/// </summary>
public sealed record LocalizationDto(Locale DefaultLocale, IReadOnlyList<Locale> EnabledLocales, string TimeZone);
