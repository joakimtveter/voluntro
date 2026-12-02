using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class OrganizationNumberTests
{
    [Theory]
    [InlineData("923609016")]   // check digit 6
    [InlineData("910000020")]   // remainder 0 gives check digit 0
    [InlineData("800000009")]   // the first digit may be 8 too
    public void A_number_with_a_valid_check_digit_is_accepted(string value) =>
        Assert.Equal(value, OrganizationNumber.Create(value).Value.Value);

    [Theory]
    [InlineData("000000000")]   // every check digit here is valid
    [InlineData("100000008")]
    [InlineData("700000001")]
    public void A_number_not_starting_with_8_or_9_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.OrganizationNumberInvalid, OrganizationNumber.Create(value).Error);

    [Theory]
    [InlineData("923 609 016")]
    [InlineData(" 923609016 ")]
    [InlineData("9 2 3 6 0 9 0 1 6")]
    public void Spaces_are_removed(string value) =>
        Assert.Equal("923609016", OrganizationNumber.Create(value).Value.Value);

    [Theory]
    [InlineData("923609017")]   // wrong check digit
    [InlineData("910000080")]   // remainder 1 needs check digit 10: no 9th digit is valid
    [InlineData("910000089")]
    public void A_wrong_check_digit_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.OrganizationNumberInvalid, OrganizationNumber.Create(value).Error);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("92360901")]      // 8 digits
    [InlineData("9236090160")]    // 10 digits
    [InlineData("923.609.016")]   // only spaces are removed
    [InlineData("923-609-016")]
    [InlineData("923\t609\t016")]
    [InlineData("NO923609016")]
    [InlineData("92360901６")]     // a full-width digit is not an ASCII digit
    public void Anything_but_9_digits_and_spaces_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.OrganizationNumberInvalid, OrganizationNumber.Create(value).Error);
}
