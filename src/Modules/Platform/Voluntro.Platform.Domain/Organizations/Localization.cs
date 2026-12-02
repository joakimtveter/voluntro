using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// The Organization's languages and time zone. Its rules live in <see cref="Create"/>: enabled locales are non-empty,
/// have no duplicates and contain the default; the time zone is an IANA ID in its exact casing.
/// </summary>
public sealed record Localization
{
    // Also the constructor EF materializes through, without calling Create.
    private Localization(Locale defaultLocale, IReadOnlyList<Locale> enabledLocales, string timeZone)
    {
        DefaultLocale = defaultLocale;
        EnabledLocales = enabledLocales;
        TimeZone = timeZone;
    }

    /// <summary>The language Voluntro falls back to when nothing more specific is known about the reader.</summary>
    public Locale DefaultLocale { get; private init; }

    /// <summary>The languages the Organization offers, in enum order. Always contains <see cref="DefaultLocale"/>.</summary>
    public IReadOnlyList<Locale> EnabledLocales { get; private init; }

    /// <summary>An IANA time zone ID, e.g. <c>Europe/Oslo</c>.</summary>
    public string TimeZone { get; private init; }

    /// <summary>
    /// Checks every rule. Duplicates are rejected, not removed. The enabled locales are stored in enum order, whatever
    /// order they come in. The time zone is not trimmed or normalized: <c>europe/oslo</c> and Windows IDs
    /// (<c>W. Europe Standard Time</c>) are rejected.
    /// </summary>
    public static Result<Localization> Create(Locale defaultLocale, IEnumerable<Locale> enabledLocales, string timeZone)
    {
        ArgumentNullException.ThrowIfNull(enabledLocales);
        ArgumentNullException.ThrowIfNull(timeZone);

        List<Locale> enabled = [.. enabledLocales];

        if (!Enum.IsDefined(defaultLocale) || !enabled.TrueForAll(Enum.IsDefined))
        {
            return OrganizationErrors.LocaleUndefined;
        }

        if (enabled.Count == 0)
        {
            return OrganizationErrors.EnabledLocalesEmpty;
        }

        if (enabled.Distinct().Count() != enabled.Count)
        {
            return OrganizationErrors.EnabledLocalesDuplicate;
        }

        if (!enabled.Contains(defaultLocale))
        {
            return OrganizationErrors.DefaultLocaleNotEnabled;
        }

        if (!IsIanaTimeZone(timeZone))
        {
            return OrganizationErrors.TimeZoneInvalid;
        }

        enabled.Sort();
        return new Localization(defaultLocale, enabled.AsReadOnly(), timeZone);
    }

    // A record compares the list by reference; two localizations are equal when their locales are. EnabledLocales is
    // always in enum order, so comparing in sequence compares the contents.
    public bool Equals(Localization? other) =>
        other is not null
        && DefaultLocale == other.DefaultLocale
        && string.Equals(TimeZone, other.TimeZone, StringComparison.Ordinal)
        && EnabledLocales.SequenceEqual(other.EnabledLocales);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(DefaultLocale);
        hash.Add(TimeZone, StringComparer.Ordinal);
        foreach (var locale in EnabledLocales)
        {
            hash.Add(locale);
        }

        return hash.ToHashCode();
    }

    // The lookup ignores case on macOS and Linux alike but gives the canonical casing in tz.Id, so comparing it
    // ordinally rejects other casings. A Windows ID resolves too, with HasIanaId false. IANA's backward-compatible
    // links (Europe/Kiev) pass.
    private static bool IsIanaTimeZone(string id) =>
        id.Length > 0
        && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var timeZone)
        && timeZone.HasIanaId
        && string.Equals(timeZone.Id, id, StringComparison.Ordinal);
}
