using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class OrganizationTests
{
    // A complete profile for the ChangeProfile tests. Value objects are immutable, so every test can share these
    // instances; each test still gets its own Organization from OrganizationWithFullProfile.
    private const string KlippenName = "Pinsemenigheten Klippen";
    private const string KlippenShortName = "Klippen Sandnes";
    private static readonly OrganizationNumber KlippenOrganizationNumber = OrganizationNumber.Create("971491272").Value;
    private static readonly ContactDetails KlippenContactDetails = new(
        Email.Create("post@klippen.net").Value,
        Phone.Create("+47 51 60 19 60").Value);
    private static readonly Website KlippenWebsite = Website.Create("https://klippen.net").Value;
    private static readonly Address KlippenAddress = Address.Create(null, "Eidsvollgata 20", "4319", "Sandnes").Value;

    [Fact]
    public void Create_sets_the_name_short_name_and_default_locale()
    {
        var organization = Organization.Create("Oslo Domkirke menighet", "Domkirken", Locale.En).Value;

        Assert.NotEqual(Guid.Empty, organization.Id.Value);
        Assert.Equal("Oslo Domkirke menighet", organization.Name);
        Assert.Equal("Domkirken", organization.ShortName);
        Assert.Equal(Locale.En, organization.Localization.DefaultLocale);
    }

    [Fact]
    public void Create_enables_every_supported_locale_in_Oslo_time()
    {
        var localization = Organization.Create("Menigheten", null, Locale.Nb).Value.Localization;

        Assert.Equal(Locales.Supported, localization.EnabledLocales);
        Assert.Equal("Europe/Oslo", localization.TimeZone);
    }

    [Fact]
    public void Create_sets_Norway_and_the_Norwegian_krone()
    {
        var organization = Organization.Create("Menigheten", null, Locale.Nb).Value;

        Assert.Equal("NO", organization.Country);
        Assert.Equal("NOK", organization.Currency);
    }

    [Fact]
    public void Create_leaves_the_rest_of_the_profile_empty()
    {
        var organization = Organization.Create("Menigheten", null, Locale.Nb).Value;

        Assert.Null(organization.ShortName);
        Assert.Null(organization.OrganizationNumber);
        Assert.Same(ContactDetails.None, organization.ContactDetails);
        Assert.Null(organization.Website);
        Assert.Null(organization.Address);
    }

    [Fact]
    public void Create_raises_no_domain_event() =>
        Assert.Empty(Organization.Create("Menigheten", null, Locale.Nb).Value.DomainEvents);

    [Fact]
    public void Name_and_short_name_are_trimmed()
    {
        var organization = Organization.Create("  Menigheten ", " Men. ", Locale.Nb).Value;

        Assert.Equal("Menigheten", organization.Name);
        Assert.Equal("Men.", organization.ShortName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void A_whitespace_only_name_is_rejected(string name) =>
        Assert.Equal(OrganizationErrors.NameRequired, Organization.Create(name, null, Locale.Nb).Error);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_whitespace_only_short_name_counts_as_none(string shortName) =>
        Assert.Null(Organization.Create("Menigheten", shortName, Locale.Nb).Value.ShortName);

    [Fact]
    public void A_name_at_the_limit_is_accepted() =>
        Assert.True(Organization.Create(new string('n', Organization.NameMaxLength), null, Locale.Nb).IsSuccess);

    [Fact]
    public void A_name_over_the_limit_is_rejected() =>
        Assert.Equal(
            OrganizationErrors.NameTooLong,
            Organization.Create(new string('n', Organization.NameMaxLength + 1), null, Locale.Nb).Error);

    [Fact]
    public void A_short_name_at_the_limit_is_accepted() =>
        Assert.True(Organization.Create("Menigheten", new string('s', Organization.ShortNameMaxLength), Locale.Nb).IsSuccess);

    [Fact]
    public void A_short_name_over_the_limit_is_rejected() =>
        Assert.Equal(
            OrganizationErrors.ShortNameTooLong,
            Organization.Create("Menigheten", new string('s', Organization.ShortNameMaxLength + 1), Locale.Nb).Error);

    [Fact]
    public void Limits_apply_after_trimming() =>
        Assert.True(Organization.Create($"  {new string('n', Organization.NameMaxLength)}  ", null, Locale.Nb).IsSuccess);

    [Fact]
    public void An_undefined_default_locale_is_rejected() =>
        Assert.Equal(OrganizationErrors.LocaleUndefined, Organization.Create("Menigheten", null, default).Error);

    [Fact]
    public void Error_codes_belong_to_the_platform_module() =>
        Assert.All(
            typeof(OrganizationErrors).GetFields().Select(field => (Voluntro.SharedKernel.Error)field.GetValue(null)!),
            error => Assert.StartsWith("platform.organization.", error.Code, StringComparison.Ordinal));

    [Fact]
    public void ChangeProfile_replaces_every_profile_field()
    {
        var organization = Organization.Create("Klippen", null, Locale.Nb).Value;

        var result = organization.ChangeProfile(
            KlippenName,
            KlippenShortName,
            KlippenOrganizationNumber,
            KlippenContactDetails,
            KlippenWebsite,
            KlippenAddress);

        Assert.True(result.IsSuccess);
        Assert.Equal(KlippenName, organization.Name);
        Assert.Equal(KlippenShortName, organization.ShortName);
        Assert.Equal(KlippenOrganizationNumber, organization.OrganizationNumber);
        Assert.Equal(KlippenContactDetails, organization.ContactDetails);
        Assert.Equal(KlippenWebsite, organization.Website);
        Assert.Equal(KlippenAddress, organization.Address);
    }

    [Fact]
    public void Rejected_ChangeProfile_leaves_the_profile_as_is()
    {
        var organization = OrganizationWithFullProfile();

        var result = organization.ChangeProfile(
            "   ",
            "Nytt kortnavn",
            null,
            ContactDetails.None,
            null,
            Address.Create(null, null, "0150", "Oslo").Value);

        Assert.Equal(OrganizationErrors.NameRequired, result.Error);
        Assert.Equal(KlippenName, organization.Name);
        Assert.Equal(KlippenShortName, organization.ShortName);
        Assert.Equal(KlippenOrganizationNumber, organization.OrganizationNumber);
        Assert.Equal(KlippenContactDetails, organization.ContactDetails);
        Assert.Equal(KlippenWebsite, organization.Website);
        Assert.Equal(KlippenAddress, organization.Address);
    }

    [Fact]
    public void ChangeProfile_clears_fields_given_null()
    {
        var organization = OrganizationWithFullProfile();

        var result = organization.ChangeProfile(
            name: KlippenName,
            shortName: null,
            organizationNumber: null,
            contactDetails: ContactDetails.None,
            website: null,
            address: null
        );

        Assert.True(result.IsSuccess);
        Assert.Null(organization.ShortName);
        Assert.Equal(KlippenName, organization.Name);
        Assert.Null(organization.OrganizationNumber);
        Assert.Equal(ContactDetails.None, organization.ContactDetails);
        Assert.Null(organization.Website);
        Assert.Null(organization.Address);
    }

    [Fact]
    public void ChangeProfile_trims_the_name_and_short_name()
    {
        var organization = OrganizationWithFullProfile();

        var result = organization.ChangeProfile(
            "New Name ",
            " New Shortname",
            organization.OrganizationNumber,
            organization.ContactDetails,
            organization.Website,
            organization.Address);

        Assert.True(result.IsSuccess);
        Assert.Equal("New Name", organization.Name);
        Assert.Equal("New Shortname", organization.ShortName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void ChangeProfile_rejects_a_white_space_only_name(string newName)
    {
        var organization = OrganizationWithFullProfile();

        var result = organization.ChangeProfile(
            newName,
            organization.ShortName,
            organization.OrganizationNumber,
            organization.ContactDetails,
            organization.Website,
            organization.Address);

        Assert.Equal(OrganizationErrors.NameRequired, result.Error);
    }

    [Fact]
    public void ChangeProfile_rejects_name_longer_than_max_length()
    {
        var organization = OrganizationWithFullProfile();

        var result = organization.ChangeProfile(
            new string('n', Organization.NameMaxLength + 1),
            organization.ShortName,
            organization.OrganizationNumber,
            organization.ContactDetails,
            organization.Website,
            organization.Address);

        Assert.Equal(OrganizationErrors.NameTooLong, result.Error);
    }

    [Fact]
    public void ChangeProfile_rejects_shortname_longer_than_max_length()
    {
        var organization = OrganizationWithFullProfile();

        var result = organization.ChangeProfile(
            organization.Name,
            new string('s', Organization.ShortNameMaxLength + 1),
            organization.OrganizationNumber,
            organization.ContactDetails,
            organization.Website,
            organization.Address);

        Assert.Equal(OrganizationErrors.ShortNameTooLong, result.Error);
    }

    [Fact]
    public void ChangeProfile_leaves_localization_country_and_currency_alone()
    {
        var organization = OrganizationWithFullProfile();
        var localizationBefore = organization.Localization;

        var result = organization.ChangeProfile(
            "Klippen menighet",
            organization.ShortName,
            organization.OrganizationNumber,
            organization.ContactDetails,
            organization.Website,
            organization.Address);

        Assert.True(result.IsSuccess);
        Assert.Equal(localizationBefore, organization.Localization);
        Assert.Equal("NO", organization.Country);
        Assert.Equal("NOK", organization.Currency);
    }

    [Fact]
    public void ChangeLocalization_replaces_the_localization()
    {
        // Create gives Nb, [Nb, En] and Europe/Oslo; differ in all three parts, so dropping any one of them fails.
        var organization = Organization.Create("Klippen", null, Locale.Nb).Value;
        var localization = Localization.Create(Locale.En, [Locale.En], "Europe/London").Value;

        organization.ChangeLocalization(localization);

        Assert.Equal(localization, organization.Localization);
    }

    [Fact]
    public void ChangeLocalization_leaves_the_profile_alone()
    {
        var organization = OrganizationWithFullProfile();

        organization.ChangeLocalization(Localization.Create(Locale.En, [Locale.En], "Europe/London").Value);

        Assert.Equal(KlippenName, organization.Name);
        Assert.Equal(KlippenShortName, organization.ShortName);
        Assert.Equal(KlippenOrganizationNumber, organization.OrganizationNumber);
        Assert.Equal(KlippenContactDetails, organization.ContactDetails);
        Assert.Equal(KlippenWebsite, organization.Website);
        Assert.Equal(KlippenAddress, organization.Address);
        Assert.Equal("NO", organization.Country);
        Assert.Equal("NOK", organization.Currency);
    }

    /// <summary>A new Organization with every profile field set to the Klippen values above.</summary>
    private static Organization OrganizationWithFullProfile()
    {
        var organization = Organization.Create("Klippen", null, Locale.Nb).Value;

        Assert.True(organization.ChangeProfile(
            KlippenName,
            KlippenShortName,
            KlippenOrganizationNumber,
            KlippenContactDetails,
            KlippenWebsite,
            KlippenAddress).IsSuccess);

        return organization;
    }
}
