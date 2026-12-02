using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class LocalizationTests
{
    private const string Oslo = "Europe/Oslo";

    [Fact]
    public void A_valid_localization_keeps_its_values()
    {
        var localization = Localization.Create(Locale.En, [Locale.Nb, Locale.En], Oslo).Value;

        Assert.Equal(Locale.En, localization.DefaultLocale);
        Assert.Equal([Locale.Nb, Locale.En], localization.EnabledLocales);
        Assert.Equal(Oslo, localization.TimeZone);
    }

    [Fact]
    public void Enabled_locales_are_stored_in_enum_order() =>
        Assert.Equal([Locale.Nb, Locale.En], Localization.Create(Locale.Nb, [Locale.En, Locale.Nb], Oslo).Value.EnabledLocales);

    [Fact]
    public void One_enabled_locale_is_enough() =>
        Assert.Equal([Locale.En], Localization.Create(Locale.En, [Locale.En], Oslo).Value.EnabledLocales);

    [Fact]
    public void No_enabled_locale_is_rejected() =>
        Assert.Equal(OrganizationErrors.EnabledLocalesEmpty, Localization.Create(Locale.Nb, [], Oslo).Error);

    [Fact]
    public void A_duplicate_is_rejected_not_removed() =>
        Assert.Equal(OrganizationErrors.EnabledLocalesDuplicate, Localization.Create(Locale.Nb, [Locale.Nb, Locale.Nb], Oslo).Error);

    [Fact]
    public void A_default_that_is_not_enabled_is_rejected() =>
        Assert.Equal(OrganizationErrors.DefaultLocaleNotEnabled, Localization.Create(Locale.Nb, [Locale.En], Oslo).Error);

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-1)]
    public void An_undefined_default_locale_is_rejected(int value) =>
        Assert.Equal(OrganizationErrors.LocaleUndefined, Localization.Create((Locale)value, [Locale.Nb], Oslo).Error);

    [Fact]
    public void An_undefined_enabled_locale_is_rejected() =>
        Assert.Equal(OrganizationErrors.LocaleUndefined, Localization.Create(Locale.Nb, [Locale.Nb, (Locale)99], Oslo).Error);

    [Theory]
    [InlineData("Europe/Oslo")]
    [InlineData("America/New_York")]
    [InlineData("Europe/Kiev")]   // a backward-compatible IANA link
    public void An_exact_IANA_time_zone_id_is_accepted(string timeZone) =>
        Assert.Equal(timeZone, Localization.Create(Locale.Nb, [Locale.Nb], timeZone).Value.TimeZone);

    [Theory]
    [InlineData("europe/oslo")]               // on macOS the lookup ignores case; the check doesn't
    [InlineData("EUROPE/OSLO")]
    [InlineData("W. Europe Standard Time")]   // a Windows ID resolves too, but isn't IANA
    [InlineData(" Europe/Oslo")]              // not trimmed
    [InlineData("Europe/Nowhere")]
    [InlineData("posixrules")]                // files in the zoneinfo directory that aren't zones
    [InlineData("Factory")]
    [InlineData("")]
    public void Anything_but_an_exact_IANA_time_zone_id_is_rejected(string timeZone) =>
        Assert.Equal(OrganizationErrors.TimeZoneInvalid, Localization.Create(Locale.Nb, [Locale.Nb], timeZone).Error);

    // TimeZoneInfo caches zones by ID ignoring case. On macOS, whose file system ignores case, this lookup caches Tokyo
    // under the wrong spelling, and the check mustn't depend on that. Tokyo, because no other test looks it up first.
    [Fact]
    public void A_lookup_in_another_casing_doesnt_change_what_is_accepted()
    {
        TimeZoneInfo.TryFindSystemTimeZoneById("asia/tokyo", out _);

        Assert.Equal("Asia/Tokyo", Localization.Create(Locale.Nb, [Locale.Nb], "Asia/Tokyo").Value.TimeZone);
        Assert.Equal(OrganizationErrors.TimeZoneInvalid, Localization.Create(Locale.Nb, [Locale.Nb], "asia/tokyo").Error);
    }

    [Fact]
    public void Localizations_with_the_same_locales_are_equal_whatever_the_input_order()
    {
        var first = Localization.Create(Locale.Nb, [Locale.Nb, Locale.En], Oslo).Value;
        var second = Localization.Create(Locale.Nb, [Locale.En, Locale.Nb], Oslo).Value;

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Localizations_with_different_locales_are_not_equal() =>
        Assert.NotEqual(
            Localization.Create(Locale.Nb, [Locale.Nb, Locale.En], Oslo).Value,
            Localization.Create(Locale.Nb, [Locale.Nb], Oslo).Value);

    [Fact]
    public void The_enabled_locales_cant_be_changed_through_the_list()
    {
        var localization = Localization.Create(Locale.Nb, [Locale.Nb], Oslo).Value;

        // Not IsReadOnly: an array says true there, yet its elements can be replaced.
        var list = Assert.IsAssignableFrom<IList<Locale>>(localization.EnabledLocales);
        Assert.Throws<NotSupportedException>(() => list[0] = Locale.En);
    }
}
