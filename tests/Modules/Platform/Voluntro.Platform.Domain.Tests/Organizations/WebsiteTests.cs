using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class WebsiteTests
{
    [Theory]
    [InlineData("https://example.no")]
    [InlineData("http://example.no/om-oss?x=1#kontakt")]
    [InlineData("HTTPS://Example.NO")]   // stored as entered, not normalized
    [InlineData("https://www.kirke.no:8443/")]
    public void An_absolute_http_or_https_uri_is_kept_as_entered(string value) =>
        Assert.Equal(value, Website.Create(value).Value.Value);

    [Fact]
    public void The_value_is_trimmed() => Assert.Equal("https://example.no", Website.Create(" https://example.no ").Value.Value);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("example.no")]
    [InlineData("www.example.no")]
    [InlineData("/om-oss")]
    [InlineData("https://")]
    [InlineData("ftp://example.no")]
    [InlineData("mailto:post@example.no")]
    [InlineData("file:///etc/passwd")]
    [InlineData("javascript:alert(1)")]
    public void Anything_else_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.WebsiteInvalid, Website.Create(value).Error);
}
