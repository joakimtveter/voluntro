using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class PhoneTests
{
    [Theory]
    [InlineData("22000000")]
    [InlineData("+47 22 00 00 00")]
    [InlineData("(+47) 220-00-000")]
    public void Digits_spaces_plus_dash_and_parentheses_are_kept_as_entered(string value) =>
        Assert.Equal(value, Phone.Create(value).Value.Value);

    [Fact]
    public void The_value_is_trimmed() => Assert.Equal("+47 22 00 00 00", Phone.Create(" +47 22 00 00 00  ").Value.Value);

    [Fact]
    public void The_maximum_length_is_accepted() =>
        Assert.True(Phone.Create(new string('1', Phone.MaxLength)).IsSuccess);

    [Fact]
    public void A_longer_value_is_rejected() =>
        Assert.Equal(OrganizationErrors.PhoneTooLong, Phone.Create(new string('1', Phone.MaxLength + 1)).Error);

    [Fact]
    public void The_length_counts_after_trimming() =>
        Assert.True(Phone.Create($"  {new string('1', Phone.MaxLength)}  ").IsSuccess);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("+()-")]           // no digit
    [InlineData("22.00.00.00")]
    [InlineData("22000000 ext 1")]
    [InlineData("tel:22000000")]
    [InlineData("٢٢٠٠٠٠٠٠")]       // Arabic-Indic digits are not ASCII digits
    public void Anything_else_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.PhoneInvalid, Phone.Create(value).Error);
}
