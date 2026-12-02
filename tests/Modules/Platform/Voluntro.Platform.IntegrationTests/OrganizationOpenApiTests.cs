using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Voluntro.Platform.Domain;

namespace Voluntro.Platform.IntegrationTests;

/// <summary>
/// The OpenAPI document (Development only) describes the Organization's locales as the enum they are, so the frontend's
/// generated client knows the supported values. No database: the document is built from the endpoints alone.
/// </summary>
public sealed class OrganizationOpenApiTests
{
    [Fact]
    public async Task The_Locale_schema_lists_the_supported_locale_codes()
    {
        var ct = TestContext.Current.CancellationToken;
        // Disposing the derived factory doesn't dispose its parent, so each gets its own using.
        await using var factory = new VoluntroApiFactory();
        await using var api = factory.WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Development));
        using var client = api.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await response.ReadJsonAsync(ct);
        var locale = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty(nameof(Locale));
        Assert.Equal(
            Locales.Supported.Select(supported => supported.ToCode()),
            locale.GetProperty("enum").EnumerateArray().Select(value => value.GetString()));
    }
}
