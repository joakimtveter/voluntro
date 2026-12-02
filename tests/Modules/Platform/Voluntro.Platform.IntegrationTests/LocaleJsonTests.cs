using System.Text.Json;
using Voluntro.BuildingBlocks.Infrastructure;
using Voluntro.Platform.Domain;

namespace Voluntro.Platform.IntegrationTests;

/// <summary>
/// <see cref="Locales.ToCode"/> gives the same string the API writes for a <see cref="Locale"/> in JSON, so the
/// locales in <c>IOrganizationSettings</c> (strings) and in the GET (the enum) can't drift apart.
/// </summary>
public sealed class LocaleJsonTests
{
    public static TheoryData<Locale> SupportedLocales => [.. Locales.Supported];

    [Theory]
    [MemberData(nameof(SupportedLocales))]
    public void ToCode_matches_the_API_JSON(Locale locale)
    {
        var options = new JsonSerializerOptions();
        JsonConventions.Apply(options);

        Assert.Equal(JsonSerializer.Serialize(locale.ToCode()), JsonSerializer.Serialize(locale, options));
    }
}
