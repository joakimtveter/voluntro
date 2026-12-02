using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// The Organization's 9-digit number in Brønnøysundregistrene (organisasjonsnummer), stored as the bare digits; the
/// frontend formats it.
/// </summary>
public sealed record OrganizationNumber
{
    public const int Length = 9;

    // The weights for the first 8 digits; the 9th is the check digit.
    private static readonly int[] _weights = [3, 2, 7, 6, 5, 4, 3, 2];

    // Also the constructor EF materializes through, without calling Create.
    private OrganizationNumber(string value) => Value = value;

    public string Value { get; private init; }

    /// <summary>
    /// Removes spaces (nothing else: <c>"923 609 016"</c> is accepted, <c>"923.609.016"</c> is not), then requires 9 digits,
    /// the first 8 or 9 (as every number Brønnøysundregistrene gives out), the last the mod-11 check digit.
    /// </summary>
    public static Result<OrganizationNumber> Create(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var digits = value.Replace(" ", string.Empty, StringComparison.Ordinal);

        return IsValid(digits) ? new OrganizationNumber(digits) : OrganizationErrors.OrganizationNumberInvalid;
    }

    private static bool IsValid(string digits)
    {
        // The check digit alone would accept 000000000.
        if (digits.Length != Length || !digits.All(char.IsAsciiDigit) || digits[0] is not ('8' or '9'))
        {
            return false;
        }

        var sum = 0;
        for (var i = 0; i < _weights.Length; i++)
        {
            sum += (digits[i] - '0') * _weights[i];
        }

        // A remainder of 0 gives check digit 0; a remainder of 1 would need check digit 10, so no such number exists.
        var remainder = sum % 11;
        var checkDigit = remainder == 0 ? 0 : 11 - remainder;

        return checkDigit < 10 && digits[Length - 1] - '0' == checkDigit;
    }
}
