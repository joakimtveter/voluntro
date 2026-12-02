using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// The Organization's website: an absolute <c>http</c> or <c>https</c> URI, stored as entered. A string, not a
/// <see cref="Uri"/>, which would normalize it.
/// </summary>
public sealed record Website
{
    // Also the constructor EF materializes through, without calling Create.
    private Website(string value) => Value = value;

    public string Value { get; private init; }

    /// <summary>Trims the value, then requires an absolute URI with the <c>http</c> or <c>https</c> scheme.</summary>
    public static Result<Website> Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var trimmed = value.Trim();

        // Uri.Scheme is always lowercase, so "HTTPS://…" passes too; the value is still stored as entered.
        var valid = Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        return valid ? new Website(trimmed) : OrganizationErrors.WebsiteInvalid;
    }
}
