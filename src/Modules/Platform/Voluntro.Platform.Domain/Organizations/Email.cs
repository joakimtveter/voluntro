using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// An email address, checked only for its shape: one <c>@</c> with text on both sides, and no whitespace, control
/// character or invisible format character, which would let a displayed address differ from where mail goes. Whether
/// it receives mail is not checked. The shape Identity will reuse.
/// </summary>
public sealed record Email
{
    /// <summary>The longest address SMTP can deliver to (RFC 5321).</summary>
    public const int MaxLength = 254;

    // Also the constructor EF materializes through, without calling Create.
    private Email(string value) => Value = value;

    public string Value { get; private init; }

    /// <summary>Trims the value, then checks its length and shape.</summary>
    public static Result<Email> Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
        {
            return OrganizationErrors.EmailTooLong;
        }

        var at = trimmed.IndexOf('@', StringComparison.Ordinal);

        var valid = at > 0
            && at < trimmed.Length - 1
            && trimmed.IndexOf('@', at + 1) < 0
            && !Text.HasHiddenCharacter(trimmed);

        return valid ? new Email(trimmed) : OrganizationErrors.EmailInvalid;
    }
}
