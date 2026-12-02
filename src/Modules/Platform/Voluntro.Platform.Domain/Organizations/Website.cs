using System.Globalization;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// The Organization's website: an absolute <c>http</c> or <c>https</c> URI, stored as entered. A string, not a
/// <see cref="Uri"/>, which would normalize it.
/// </summary>
public sealed record Website
{
    /// <summary>The longest URL every mainstream browser handles.</summary>
    public const int MaxLength = 2000;

    // Also the constructor EF materializes through, without calling Create.
    private Website(string value) => Value = value;

    public string Value { get; private init; }

    /// <summary>
    /// Trims the value, then requires an absolute URI with the <c>http</c> or <c>https</c> scheme, written out as
    /// <c>scheme://</c>, with no user info, whitespace, control character, invisible format character or backslash.
    /// </summary>
    public static Result<Website> Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
        {
            return OrganizationErrors.WebsiteTooLong;
        }

        // Uri.TryCreate is lenient: it accepts "http:example.no" and "https://example.no\om-oss" and normalizes them
        // internally. The value is stored as entered, so it must already be in the form a browser reads as absolute.
        // Uri.Scheme is always lowercase, so "HTTPS://…" passes too. User info is refused: in
        // "https://kirke.no@example.com" the host is example.com, a classic way to disguise where a link leads.
        var valid = Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && trimmed.StartsWith(uri.Scheme + Uri.SchemeDelimiter, StringComparison.OrdinalIgnoreCase)
            && uri.UserInfo.Length == 0
            && !trimmed.Any(IsForbidden);

        return valid ? new Website(trimmed) : OrganizationErrors.WebsiteInvalid;
    }

    // Format characters (Unicode category Cf: U+200B zero-width space, U+202E right-to-left override, …) are neither
    // whitespace nor control characters, but they are invisible, so a displayed URL could hide where it leads.
    private static bool IsForbidden(char c) =>
        c == '\\'
        || char.IsWhiteSpace(c)
        || char.IsControl(c)
        || char.GetUnicodeCategory(c) == UnicodeCategory.Format;
}
