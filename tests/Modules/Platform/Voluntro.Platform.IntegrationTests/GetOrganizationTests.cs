using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.Platform.Infrastructure.Persistence;
using Voluntro.Platform.IntegrationTests.Database;

namespace Voluntro.Platform.IntegrationTests;

/// <summary><c>GET /api/platform/organization</c> over HTTP: 404 until Setup, then the agreed shape with its version.</summary>
public sealed class GetOrganizationTests(PlatformDatabase database) : DatabaseTests(database)
{
    private const string Url = "/api/platform/organization";

    [Fact]
    public async Task Before_Setup_it_is_not_found()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = Api.CreateClient();

        using var response = await client.GetAsync(Url, ct);

        using var body = await response.ReadProblemAsync(HttpStatusCode.NotFound, ct);
        Assert.Equal("platform.organization.not_found", body.Code());
    }

    [Fact]
    public async Task A_new_Organization_has_only_what_Setup_gives_it()
    {
        var ct = TestContext.Current.CancellationToken;
        var organization = Organization.Create("Menigheten", null, Locale.En).Value;
        await SaveAsync<PlatformDbContext>(organization);
        using var client = Api.CreateClient();

        using var response = await client.GetAsync(Url, ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await response.ReadJsonAsync(ct);
        AssertJson(
            $$"""
            {
              "id": "{{organization.Id}}",
              "profile": { "name": "Menigheten", "contactDetails": {} },
              "localization": { "defaultLocale": "en", "enabledLocales": ["nb", "en"], "timeZone": "Europe/Oslo" },
              "country": "NO",
              "currency": "NOK",
              "version": {{await VersionAsync(ct)}}
            }
            """,
            body);
    }

    // The profile values are written with SQL: nothing in the domain sets them until #28.
    [Fact]
    public async Task A_full_profile_is_returned_in_the_agreed_shape()
    {
        var ct = TestContext.Current.CancellationToken;
        var organization = Organization.Create("Menigheten", "Men.", Locale.Nb).Value;
        await SaveAsync<PlatformDbContext>(organization);
        await using (var scope = CreateScope())
        {
            await Db(scope).Database.ExecuteSqlAsync(
                $"""
                UPDATE platform.organization SET
                    organization_number = '923609016',
                    contact_email = 'post@example.no',
                    contact_phone = '+47 22 00 00 00',
                    website = 'https://example.no',
                    address_care_of = 'c/o Kari',
                    address_street = 'Kirkegata 1',
                    address_postal_code = '0150',
                    address_city = 'Oslo'
                """,
                ct);
        }

        using var client = Api.CreateClient();

        using var response = await client.GetAsync(Url, ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await response.ReadJsonAsync(ct);
        AssertJson(
            $$"""
            {
              "id": "{{organization.Id}}",
              "profile": {
                "name": "Menigheten",
                "shortName": "Men.",
                "organizationNumber": "923609016",
                "contactDetails": { "email": "post@example.no", "phone": "+47 22 00 00 00" },
                "website": "https://example.no",
                "address": { "careOf": "c/o Kari", "street": "Kirkegata 1", "postalCode": "0150", "city": "Oslo" }
              },
              "localization": { "defaultLocale": "nb", "enabledLocales": ["nb", "en"], "timeZone": "Europe/Oslo" },
              "country": "NO",
              "currency": "NOK",
              "version": {{await VersionAsync(ct)}}
            }
            """,
            body);
    }

    // The version as Postgres has it now (xmin), which an update will have to send back.
    private async Task<uint> VersionAsync(CancellationToken ct)
    {
        await using var scope = CreateScope();
        return await Db(scope).Organizations.Select(o => o.Version).SingleAsync(ct);
    }

    // Compares the whole document, so a member that should be left out (a null) fails the test as surely as a wrong value.
    private static void AssertJson(string expected, JsonDocument actual)
    {
        using var expectedDocument = JsonDocument.Parse(expected);

        Assert.True(
            JsonElement.DeepEquals(expectedDocument.RootElement, actual.RootElement),
            $"Expected:{Environment.NewLine}{expectedDocument.RootElement}{Environment.NewLine}Actual:{Environment.NewLine}{actual.RootElement}");
    }

    private static PlatformDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
}
