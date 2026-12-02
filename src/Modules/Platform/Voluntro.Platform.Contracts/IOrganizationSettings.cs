using Voluntro.SharedKernel;

namespace Voluntro.Platform.Contracts;

/// <summary>
/// The Organization's settings that other modules need: its name for senders and headers, and its locales and time zone
/// for anything that speaks to or schedules for a reader nothing more is known about. A plain read on every call, with
/// no cache.
/// </summary>
/// <remarks>
/// Before Setup there is no Organization, and <see cref="GetAsync"/> fails with a NotFound error
/// (<c>platform.organization.not_found</c>); check <see cref="Error.Type"/>. Contact details, address, country and
/// currency are added when a consumer needs them.
/// </remarks>
public interface IOrganizationSettings
{
    Task<Result<OrganizationSettingsDto>> GetAsync(CancellationToken cancellationToken);
}

/// <summary>The Organization's settings as other modules see them.</summary>
/// <param name="DefaultLocale">A locale code, e.g. <c>"nb"</c>: the same strings the API uses.</param>
/// <param name="EnabledLocales">Locale codes, in Platform's order; always includes <paramref name="DefaultLocale"/>.</param>
/// <param name="TimeZone">An IANA time zone ID, e.g. <c>"Europe/Oslo"</c>.</param>
public sealed record OrganizationSettingsDto(
    string Name,
    string? ShortName,
    string DefaultLocale,
    IReadOnlyList<string> EnabledLocales,
    string TimeZone);
