namespace Voluntro.Platform.Domain;

/// <summary>
/// A language Voluntro supports. Starts at 1, so <c>default(Locale)</c> is not a locale; an undefined value is
/// rejected wherever one is stored. <see cref="Locales.ToCode"/> gives the string form (<c>"nb"</c>).
/// </summary>
public enum Locale
{
    Nb = 1,
    En = 2,
}

public static class Locales
{
    /// <summary>Every supported locale, in enum order (the order enabled locales are stored in).</summary>
    public static IReadOnlyList<Locale> Supported { get; } = Array.AsReadOnly(Enum.GetValues<Locale>());

    /// <summary>
    /// The locale's code, as the API writes it in JSON (<c>"nb"</c>). The one place that gives the string form; a test
    /// pins it to the API's JSON.
    /// </summary>
    /// <exception cref="System.Runtime.CompilerServices.SwitchExpressionException">The value is not a defined locale.</exception>
    public static string ToCode(this Locale locale) =>
#pragma warning disable CS8524 // An undefined value is a bug and throws. No default branch, so a new locale fails to compile here (CS8509).
        locale switch
        {
            Locale.Nb => "nb",
            Locale.En => "en",
        };
#pragma warning restore CS8524
}
