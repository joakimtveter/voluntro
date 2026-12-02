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
    public void Anything_else_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.EmailInvalid, Email.Create(value).Error);
}
