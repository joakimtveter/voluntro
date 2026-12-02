using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class EmailTests
{
    [Theory]
    [InlineData("post@example.no")]
    [InlineData("a@b")]
    [InlineData("Ola.Nordmann+kirke@example.no")]
    public void One_at_sign_with_text_on_both_sides_is_accepted(string value) =>
        Assert.Equal(value, Email.Create(value).Value.Value);

    [Fact]
    public void The_value_is_trimmed() => Assert.Equal("post@example.no", Email.Create("  post@example.no ").Value.Value);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("post.example.no")]
    [InlineData("post@@example.no")]
    [InlineData("post@example@no")]
    [InlineData("@example.no")]
    [InlineData("post@")]
    [InlineData("post @example.no")]
    [InlineData("post@exa\tmple.no")]
    [InlineData("post@example.no\u0007")]        // a control character
    [InlineData("post@exa\u200Bmple.no")]        // zero-width space: a format character, not whitespace
    [InlineData("post@\u202Eon.elpmaxe")]        // right-to-left override: displayed as post@example.no
    [InlineData("post@exa\U000E0041mple.no")]    // a tag character: a format character outside the BMP
    public void Anything_else_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.EmailInvalid, Email.Create(value).Error);

    // Not an InlineData case: an attribute stores its strings as UTF-8, which can't hold a lone surrogate.
    [Fact]
    public void A_lone_surrogate_is_rejected() =>
        Assert.Equal(OrganizationErrors.EmailInvalid, Email.Create("post@example.no\uD800").Error);

    [Fact]
    public void A_value_at_the_limit_is_accepted() => Assert.True(Email.Create(OfLength(Email.MaxLength)).IsSuccess);

    [Fact]
    public void A_value_over_the_limit_is_rejected() =>
        Assert.Equal(OrganizationErrors.EmailTooLong, Email.Create(OfLength(Email.MaxLength + 1)).Error);

    [Fact]
    public void The_limit_applies_after_trimming() =>
        Assert.True(Email.Create($" {OfLength(Email.MaxLength)} ").IsSuccess);

    private static string OfLength(int length)
    {
        const string domain = "@example.no";
        return new string('a', length - domain.Length) + domain;
    }
}
