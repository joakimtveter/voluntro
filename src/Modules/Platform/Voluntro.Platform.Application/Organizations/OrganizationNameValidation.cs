using Voluntro.Platform.Domain.Organizations;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.Application.Organizations;

/// <summary>
/// The name rules for requests, shared by <see cref="CreateOrganizationValidator"/> and the profile update's validator.
/// They mirror <see cref="Organization"/>'s own name check (<c>CheckNames</c>) with the same constants: change one,
/// check the other.
/// </summary>
internal static class OrganizationNameValidation
{
    public static void AddNameErrors(this ICollection<FieldError> errors, string? name, string? shortName)
    {
        ArgumentNullException.ThrowIfNull(errors);

        // Declared non-nullable, but a client can still leave it out. Whitespace-only counts as missing, and the limit
        // applies after trimming, as in the domain.
        var trimmedName = name?.Trim();
        if (string.IsNullOrEmpty(trimmedName))
        {
            errors.Add(new FieldError("name", FieldErrorCodes.Required));
        }
        else if (trimmedName.Length > Organization.NameMaxLength)
        {
            errors.Add(new FieldError("name", FieldErrorCodes.TooLong));
        }

        // Optional: whitespace-only is simply none.
        if (shortName?.Trim().Length > Organization.ShortNameMaxLength)
        {
            errors.Add(new FieldError("shortName", FieldErrorCodes.TooLong));
        }
    }
}
