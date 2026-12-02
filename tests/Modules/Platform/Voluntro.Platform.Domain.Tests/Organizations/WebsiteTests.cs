using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class WebsiteTests
{
    [Theory]
    [InlineData("https://example.no")]
    [InlineData("http://example.no/om-oss?x=1#kontakt")]
    [InlineData("HTTPS://Example.NO")]   // stored as entered, not normalized
    [InlineData("https://www.kirke.no:8443/")]
    [InlineData("https://example.no/@kirke")]   // an '@' in the path is not user info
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
    [InlineData("http:example.no")]              // Uri.TryCreate accepts it, a browser reads it as relative
    [InlineData("http:/example.no")]
    [InlineData("https://example.no\\om-oss")]   // Uri.TryCreate turns the backslash into '/'
    [InlineData("https://example.no/om oss")]
    [InlineData("https://example.no/\u0001")]
    [InlineData("https://exa\u200Bmple.no")]     // zero-width space: a format character, not whitespace
    [InlineData("https://example.no/\u202Etxt")] // right-to-left override
    [InlineData("https://exa\U000E0041mple.no")] // a tag character: a format character outside the BMP, in the host
    [InlineData("https://example.no/\U0001BCA0")] // U+1BCA0 shorthand format letter overlap: also Cf, outside the BMP
    [InlineData("https://kirke.no@example.com")] // user info: the host is example.com
    [InlineData("https://user:pw@example.no")]
    public void Anything_else_is_rejected(string value) =>
        Assert.Equal(OrganizationErrors.WebsiteInvalid, Website.Create(value).Error);

    [Fact]
    public void A_value_at_the_limit_is_accepted() => Assert.True(Website.Create(OfLength(Website.MaxLength)).IsSuccess);

    [Fact]
    public void A_value_over_the_limit_is_rejected() =>
        Assert.Equal(OrganizationErrors.WebsiteTooLong, Website.Create(OfLength(Website.MaxLength + 1)).Error);

    [Fact]
    public void The_limit_applies_after_trimming() =>
        Assert.True(Website.Create($" {OfLength(Website.MaxLength)} ").IsSuccess);

    private static string OfLength(int length)
    {
        const string prefix = "https://example.no/";
        return prefix + new string('a', length - prefix.Length);
    }
}
