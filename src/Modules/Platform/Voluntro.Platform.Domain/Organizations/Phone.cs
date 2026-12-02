using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>A phone number as entered (<c>"+47 22 00 00 00"</c>); not normalized.</summary>
public sealed record Phone
{
    public const int MaxLength = 30;

    // Also the constructor EF materializes through, without calling Create.
    private Phone(string value) => Value = value;

    public string Value { get; private init; }

    /// <summary>Trims the value, then allows digits, spaces, <c>+</c>, <c>-</c>, <c>(</c> and <c>)</c>, with at least one digit.</summary>
    public static Result<Phone> Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
        {
            return OrganizationErrors.PhoneTooLong;
        }

        return trimmed.All(IsAllowed) && trimmed.Any(char.IsAsciiDigit)
            ? new Phone(trimmed)
            : OrganizationErrors.PhoneInvalid;
    }

    private static bool IsAllowed(char c) => char.IsAsciiDigit(c) || c is ' ' or '+' or '-' or '(' or ')';
}
