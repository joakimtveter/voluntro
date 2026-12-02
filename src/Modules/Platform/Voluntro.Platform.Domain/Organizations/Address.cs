using Voluntro.SharedKernel;

namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// A Norwegian postal address. Postal code and city are always present; c/o and street are optional. No address at
/// all is a <see langword="null"/> <see cref="Address"/>, so a street alone is invalid.
/// </summary>
/// <remarks>The c/o line usually names a person: no part of an Address goes in an error's detail or a log.</remarks>
public sealed record Address
{
    public const int CareOfMaxLength = 100;
    public const int StreetMaxLength = 200;
    public const int PostalCodeLength = 4;
    public const int CityMaxLength = 100;

    // Also the constructor EF materializes through, without calling Create.
    private Address(string? careOf, string? street, string postalCode, string city)
    {
        CareOf = careOf;
        Street = street;
        PostalCode = postalCode;
        City = city;
    }

    public string? CareOf { get; private init; }

    public string? Street { get; private init; }

    /// <summary>4 digits.</summary>
    public string PostalCode { get; private init; }

    public string City { get; private init; }

    /// <summary>
    /// Trims every part; a null or whitespace-only part counts as missing. Postal code and city are required, and a
    /// missing one is an error, not an exception: a request that leaves it out binds it as null.
    /// </summary>
    public static Result<Address> Create(string? careOf, string? street, string? postalCode, string? city)
    {
        var trimmedCareOf = Text.TrimToNull(careOf);
        var trimmedStreet = Text.TrimToNull(street);
        var trimmedPostalCode = Text.TrimToNull(postalCode);
        var trimmedCity = Text.TrimToNull(city);

        if (trimmedCareOf?.Length > CareOfMaxLength)
        {
            return OrganizationErrors.AddressCareOfTooLong;
        }

        if (trimmedStreet?.Length > StreetMaxLength)
        {
            return OrganizationErrors.AddressStreetTooLong;
        }

        if (trimmedPostalCode is null)
        {
            return OrganizationErrors.AddressPostalCodeRequired;
        }

        if (trimmedPostalCode.Length != PostalCodeLength || !trimmedPostalCode.All(char.IsAsciiDigit))
        {
            return OrganizationErrors.AddressPostalCodeInvalid;
        }

        if (trimmedCity is null)
        {
            return OrganizationErrors.AddressCityRequired;
        }

        if (trimmedCity.Length > CityMaxLength)
        {
            return OrganizationErrors.AddressCityTooLong;
        }

        return new Address(trimmedCareOf, trimmedStreet, trimmedPostalCode, trimmedCity);
    }
}
