using Microsoft.Extensions.DependencyInjection;
using Voluntro.Platform.Contracts;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.Platform.Infrastructure.Persistence;
using Voluntro.Platform.IntegrationTests.Database;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.IntegrationTests;

/// <summary><see cref="IOrganizationSettings"/> as another module gets it: from the container, by its Contracts interface.</summary>
public sealed class OrganizationSettingsTests(PlatformDatabase database) : DatabaseTests(database)
{
    [Fact]
    public async Task Before_Setup_the_settings_are_not_found()
    {
        var result = await GetSettingsAsync();

        Assert.Equal(ErrorType.NotFound, result.Error?.Type);
        Assert.Equal("platform.organization.not_found", result.Error?.Code);
    }

    [Fact]
    public async Task The_settings_carry_the_names_locale_codes_and_time_zone()
    {
        await SaveAsync<PlatformDbContext>(Organization.Create("Menigheten", "Men.", Locale.En).Value);

        var settings = (await GetSettingsAsync()).Value;

        Assert.Equal("Menigheten", settings.Name);
        Assert.Equal("Men.", settings.ShortName);
        Assert.Equal("en", settings.DefaultLocale);
        Assert.Equal(["nb", "en"], settings.EnabledLocales);
        Assert.Equal("Europe/Oslo", settings.TimeZone);
    }

    [Fact]
    public async Task A_missing_short_name_is_null()
    {
        await SaveAsync<PlatformDbContext>(Organization.Create("Menigheten", null, Locale.Nb).Value);

        Assert.Null((await GetSettingsAsync()).Value.ShortName);
    }

    private async Task<Result<OrganizationSettingsDto>> GetSettingsAsync()
    {
        await using var scope = CreateScope();
        var settings = scope.ServiceProvider.GetRequiredService<IOrganizationSettings>();

        return await settings.GetAsync(TestContext.Current.CancellationToken);
    }
}
