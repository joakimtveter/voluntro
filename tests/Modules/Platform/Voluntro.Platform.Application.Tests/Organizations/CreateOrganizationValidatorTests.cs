using Voluntro.Platform.Application.Organizations;
using Voluntro.Platform.Domain;
using Voluntro.Platform.Domain.Organizations;
using Voluntro.SharedKernel;

namespace Voluntro.Platform.Application.Tests.Organizations;

public sealed class CreateOrganizationValidatorTests
{
    private static readonly CreateOrganizationValidator Validator = new();

    [Fact]
    public void A_complete_command_is_valid() =>
        Assert.Empty(Validator.Validate(new CreateOrganization("Menigheten", "Men.", Locale.Nb)));

    [Fact]
    public void The_short_name_is_optional() =>
        Assert.Empty(Validator.Validate(new CreateOrganization("Menigheten", null, Locale.En)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void A_missing_or_whitespace_only_name_is_required(string? name) =>
        AssertSingleError(new CreateOrganization(name!, null, Locale.Nb), "name", FieldErrorCodes.Required);

    [Fact]
    public void A_name_over_the_limit_is_too_long() =>
        AssertSingleError(
            new CreateOrganization(new string('n', Organization.NameMaxLength + 1), null, Locale.Nb),
            "name",
            FieldErrorCodes.TooLong);

    [Fact]
    public void The_name_limit_applies_after_trimming() =>
        Assert.Empty(Validator.Validate(new CreateOrganization($"  {new string('n', Organization.NameMaxLength)}  ", null, Locale.Nb)));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_whitespace_only_short_name_is_valid(string shortName) =>
        Assert.Empty(Validator.Validate(new CreateOrganization("Menigheten", shortName, Locale.Nb)));

    [Fact]
    public void A_short_name_over_the_limit_is_too_long() =>
        AssertSingleError(
            new CreateOrganization("Menigheten", new string('s', Organization.ShortNameMaxLength + 1), Locale.Nb),
            "shortName",
            FieldErrorCodes.TooLong);

    [Fact]
    public void The_short_name_limit_applies_after_trimming() =>
        Assert.Empty(Validator.Validate(new CreateOrganization("Menigheten", $" {new string('s', Organization.ShortNameMaxLength)} ", Locale.Nb)));

    [Fact]
    public void A_missing_default_locale_is_required() =>
        AssertSingleError(new CreateOrganization("Menigheten", null, null), "defaultLocale", FieldErrorCodes.Required);

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public void An_undefined_default_locale_is_an_invalid_value(int value) =>
        AssertSingleError(new CreateOrganization("Menigheten", null, (Locale)value), "defaultLocale", FieldErrorCodes.InvalidValue);

    [Fact]
    public void Every_problem_is_reported_in_field_order() =>
        Assert.Equal(
            [
                new FieldError("name", FieldErrorCodes.Required),
                new FieldError("shortName", FieldErrorCodes.TooLong),
                new FieldError("defaultLocale", FieldErrorCodes.Required),
            ],
            Validator.Validate(new CreateOrganization(" ", new string('s', Organization.ShortNameMaxLength + 1), null)));

    public static TheoryData<string, string?, Locale> ValidCommands => new()
    {
        { "Menigheten", null, Locale.Nb },
        { "  Menigheten  ", "   ", Locale.En },
        { new string('n', Organization.NameMaxLength), new string('s', Organization.ShortNameMaxLength), Locale.Nb },
        { $" {new string('n', Organization.NameMaxLength)} ", $" {new string('s', Organization.ShortNameMaxLength)} ", Locale.En },
    };

    // The validator and the domain share their limits, so whatever passes validation is accepted by the domain.
    [Theory]
    [MemberData(nameof(ValidCommands))]
    public void A_valid_command_never_fails_in_the_domain(string name, string? shortName, Locale defaultLocale)
    {
        Assert.Empty(Validator.Validate(new CreateOrganization(name, shortName, defaultLocale)));

        Assert.True(Organization.Create(name, shortName, defaultLocale).IsSuccess);
    }

    private static void AssertSingleError(CreateOrganization command, string field, string code) =>
        Assert.Equal(new FieldError(field, code), Assert.Single(Validator.Validate(command)));
}
