using System.Runtime.CompilerServices;

namespace Voluntro.Platform.Domain.Tests;

public sealed class LocaleTests
{
    [Theory]
    [InlineData(Locale.Nb, "nb")]
    [InlineData(Locale.En, "en")]
    public void ToCode_gives_the_locale_code(Locale locale, string code) => Assert.Equal(code, locale.ToCode());

    [Fact]
    public void ToCode_throws_for_an_undefined_value() =>
        Assert.Throws<SwitchExpressionException>(() => ((Locale)0).ToCode());

    [Fact]
    public void Default_is_not_a_locale() => Assert.False(Enum.IsDefined(default(Locale)));

    [Fact]
    public void Supported_lists_every_locale_in_enum_order() =>
        Assert.Equal([Locale.Nb, Locale.En], Locales.Supported);
}
