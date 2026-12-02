using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// The Organization's errors. The validation ones are the domain's own guard: validators check the same rules first
/// (reusing the limits and factories), so a valid request never gets one. No detail names a value, since a value may be
/// personal data.
/// </summary>
public static class OrganizationErrors
{
    public static readonly Error NotFound = Error.NotFound("platform.organization.not_found", "The Organization hasn't been set up.");

    public static readonly Error AlreadyExists = Error.Conflict("platform.organization.already_exists", "The Organization has already been set up.");

    public static readonly Error NameRequired = Error.Validation("platform.organization.name_required");

    public static readonly Error NameTooLong = Error.Validation("platform.organization.name_too_long");

    public static readonly Error ShortNameTooLong = Error.Validation("platform.organization.short_name_too_long");

    public static readonly Error OrganizationNumberInvalid = Error.Validation(
        "platform.organization.organization_number_invalid", "Not 9 digits starting with 8 or 9, with a valid mod-11 check digit.");

    public static readonly Error EmailTooLong = Error.Validation("platform.organization.email_too_long");

    public static readonly Error EmailInvalid = Error.Validation(
        "platform.organization.email_invalid", "Not one '@' with text on both sides and no whitespace.");

    public static readonly Error PhoneTooLong = Error.Validation("platform.organization.phone_too_long");

    public static readonly Error PhoneInvalid = Error.Validation(
        "platform.organization.phone_invalid", "Only digits, spaces, '+', '-', '(' and ')' are allowed, with at least one digit.");

    public static readonly Error WebsiteTooLong = Error.Validation("platform.organization.website_too_long");

    public static readonly Error WebsiteInvalid = Error.Validation(
        "platform.organization.website_invalid", "Not an absolute http or https URI written as scheme://, with no user info, whitespace, control or format character, or backslash.");

    public static readonly Error AddressCareOfTooLong = Error.Validation("platform.organization.address_care_of_too_long");

    public static readonly Error AddressStreetTooLong = Error.Validation("platform.organization.address_street_too_long");

    public static readonly Error AddressPostalCodeRequired = Error.Validation("platform.organization.address_postal_code_required");

    public static readonly Error AddressPostalCodeInvalid = Error.Validation(
        "platform.organization.address_postal_code_invalid", "Not 4 digits.");

    public static readonly Error AddressCityRequired = Error.Validation("platform.organization.address_city_required");

    public static readonly Error AddressCityTooLong = Error.Validation("platform.organization.address_city_too_long");

    public static readonly Error LocaleUndefined = Error.Validation(
        "platform.organization.locale_undefined", "Not a supported locale.");

    public static readonly Error EnabledLocalesEmpty = Error.Validation(
        "platform.organization.enabled_locales_empty", "At least one locale must be enabled.");

    public static readonly Error EnabledLocalesDuplicate = Error.Validation(
        "platform.organization.enabled_locales_duplicate", "A locale is enabled more than once.");

    public static readonly Error DefaultLocaleNotEnabled = Error.Validation(
        "platform.organization.default_locale_not_enabled", "The default locale must be one of the enabled locales.");

    public static readonly Error TimeZoneInvalid = Error.Validation(
        "platform.organization.time_zone_invalid", "Not an IANA time zone ID in its exact casing.");
}
