using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class AddressTests
{
    [Fact]
    public void Every_part_is_kept()
    {
        var address = Address.Create("c/o Kari", "Kirkegata 1", "0150", "Oslo").Value;

        Assert.Equal("c/o Kari", address.CareOf);
        Assert.Equal("Kirkegata 1", address.Street);
        Assert.Equal("0150", address.PostalCode);
        Assert.Equal("Oslo", address.City);
    }

    [Fact]
    public void Postal_code_and_city_alone_are_an_address()
    {
        var address = Address.Create(null, null, "0150", "Oslo").Value;

        Assert.Null(address.CareOf);
        Assert.Null(address.Street);
    }

    [Fact]
    public void Every_part_is_trimmed_and_whitespace_only_counts_as_missing()
    {
        var address = Address.Create("  ", " Kirkegata 1 ", " 0150 ", " Oslo ").Value;

        Assert.Null(address.CareOf);
        Assert.Equal("Kirkegata 1", address.Street);
        Assert.Equal("0150", address.PostalCode);
        Assert.Equal("Oslo", address.City);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_street_without_postal_code_is_rejected(string? postalCode) =>
        Assert.Equal(OrganizationErrors.AddressPostalCodeRequired, Address.Create(null, "Kirkegata 1", postalCode, "Oslo").Error);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_postal_code_without_city_is_rejected(string? city) =>
        Assert.Equal(OrganizationErrors.AddressCityRequired, Address.Create(null, null, "0150", city).Error);

    [Theory]
    [InlineData("150")]
    [InlineData("01500")]
    [InlineData("O150")]
    [InlineData("01 50")]
    [InlineData("０１５０")]   // full-width digits are not ASCII digits
    public void A_postal_code_that_is_not_4_digits_is_rejected(string postalCode) =>
        Assert.Equal(OrganizationErrors.AddressPostalCodeInvalid, Address.Create(null, null, postalCode, "Oslo").Error);

    [Fact]
    public void Each_part_is_accepted_at_its_maximum_length() =>
        Assert.True(Address.Create(
            new string('c', Address.CareOfMaxLength),
            new string('s', Address.StreetMaxLength),
            "0150",
            new string('o', Address.CityMaxLength)).IsSuccess);

    [Fact]
    public void A_care_of_over_the_limit_is_rejected() =>
        Assert.Equal(
            OrganizationErrors.AddressCareOfTooLong,
            Address.Create(new string('c', Address.CareOfMaxLength + 1), null, "0150", "Oslo").Error);

    [Fact]
    public void A_street_over_the_limit_is_rejected() =>
        Assert.Equal(
            OrganizationErrors.AddressStreetTooLong,
            Address.Create(null, new string('s', Address.StreetMaxLength + 1), "0150", "Oslo").Error);

    [Fact]
    public void A_city_over_the_limit_is_rejected() =>
        Assert.Equal(
            OrganizationErrors.AddressCityTooLong,
            Address.Create(null, null, "0150", new string('o', Address.CityMaxLength + 1)).Error);

    [Fact]
    public void Limits_apply_after_trimming() =>
        Assert.True(Address.Create(null, null, "0150", $" {new string('o', Address.CityMaxLength)} ").IsSuccess);

    [Fact]
    public void Addresses_compare_by_value() =>
        Assert.Equal(Address.Create(null, "Kirkegata 1", "0150", "Oslo").Value, Address.Create(null, "Kirkegata 1", "0150", "Oslo").Value);
}
