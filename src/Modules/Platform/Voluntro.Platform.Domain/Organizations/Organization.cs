using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// The organization this Installation serves; there is exactly one, from Setup on (a unique index on a constant
/// column keeps out a second row). Its profile fields sit flat on it, since no rule spans them; its languages and time
/// zone are one <see cref="Localization"/>.
/// </summary>
public sealed class Organization : AggregateRoot<OrganizationId>
{
    public const int NameMaxLength = 200;
    public const int ShortNameMaxLength = 50;

    // Norway only for now. Set here and changed by nothing: changing the currency once Payments exists would corrupt
    // amounts.
    private const string Norway = "NO";
    private const string NorwegianKrone = "NOK";
    private const string OsloTimeZone = "Europe/Oslo";

    private Organization(OrganizationId id, string name, string? shortName, Localization localization)
        : base(id)
    {
        Name = name;
        ShortName = shortName;
        ContactDetails = ContactDetails.None;
        Localization = localization;
        Country = Norway;
        Currency = NorwegianKrone;
    }

#pragma warning disable CS8618 // EF sets every property after constructing the Organization.
    // For EF Core: it binds constructor parameters only to scalar properties, and Localization is a complex type.
    private Organization()
    {
    }
#pragma warning restore CS8618

    public string Name { get; private set; }

    public string? ShortName { get; private set; }

    public OrganizationNumber? OrganizationNumber { get; private set; }

    /// <summary>Never null; <see cref="ContactDetails.None"/> when there are none.</summary>
    public ContactDetails ContactDetails { get; private set; }

    public Website? Website { get; private set; }

    public Address? Address { get; private set; }

    public Localization Localization { get; private set; }

    /// <summary>ISO 3166-1 alpha-2: <c>"NO"</c>.</summary>
    public string Country { get; private set; }

    /// <summary>ISO 4217: <c>"NOK"</c>.</summary>
    public string Currency { get; private set; }

    /// <summary>
    /// Creates the Organization with the time zone <c>Europe/Oslo</c>, every supported locale enabled (so the default
    /// is always among them), and Norway's country and currency. Name and short name are trimmed; a whitespace-only
    /// short name counts as none.
    /// </summary>
    /// <exception cref="InvalidOperationException">The host can't load <c>Europe/Oslo</c> (no tzdata or no ICU).</exception>
    public static Result<Organization> Create(string name, string? shortName, Locale defaultLocale)
    {
        ArgumentNullException.ThrowIfNull(name);

        var names = CheckNames(name, shortName);
        if (names.IsFailure)
        {
            return names.Error;
        }

        var localization = Localization.Create(defaultLocale, Locales.Supported, OsloTimeZone);
        if (localization.IsFailure)
        {
            // The time zone is a constant, so a host that rejects it lacks tzdata or ICU: a deployment fault the client
            // can't fix, not a validation error.
            if (localization.Error == OrganizationErrors.TimeZoneInvalid)
            {
                throw new InvalidOperationException(
                    $"This host can't load the time zone {OsloTimeZone}. The API needs the tzdata package and ICU (no invariant globalization).");
            }

            return localization.Error;
        }

        var (trimmedName, trimmedShortName) = names.Value;
        return new Organization(OrganizationId.New(), trimmedName, trimmedShortName, localization.Value);
    }

    /// <summary>
    /// Replaces the whole profile, as the profile settings page saves it: a <see langword="null"/> field clears it, and
    /// no contact details is <see cref="ContactDetails.None"/>. Name and short name follow the same rules as in
    /// <see cref="Create"/>. On failure nothing changes.
    /// </summary>
    public Result ChangeProfile(
        string name,
        string? shortName,
        OrganizationNumber? organizationNumber,
        ContactDetails contactDetails,
        Website? website,
        Address? address)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(contactDetails);

        // Check everything before changing anything, so a failure leaves the profile as it was.
        var names = CheckNames(name, shortName);
        if (names.IsFailure)
        {
            return names.Error;
        }

        (Name, ShortName) = names.Value;
        OrganizationNumber = organizationNumber;
        ContactDetails = contactDetails;
        Website = website;
        Address = address;

        return Result.Success();
    }

    /// <summary>
    /// Replaces the whole localization, as the localization settings page saves it. Can't fail: a
    /// <see cref="Organizations.Localization"/> is valid once <see cref="Localization.Create"/> has built it.
    /// </summary>
    public void ChangeLocalization(Localization localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        Localization = localization;
    }

    // The name rules Create and ChangeProfile share: both trimmed, the name required, a whitespace-only short name none.
    private static Result<(string Name, string? ShortName)> CheckNames(string name, string? shortName)
    {
        var trimmedName = Text.TrimToNull(name);
        if (trimmedName is null)
        {
            return OrganizationErrors.NameRequired;
        }

        if (trimmedName.Length > NameMaxLength)
        {
            return OrganizationErrors.NameTooLong;
        }

        var trimmedShortName = Text.TrimToNull(shortName);
        if (trimmedShortName?.Length > ShortNameMaxLength)
        {
            return OrganizationErrors.ShortNameTooLong;
        }

        return (trimmedName, trimmedShortName);
    }
}
