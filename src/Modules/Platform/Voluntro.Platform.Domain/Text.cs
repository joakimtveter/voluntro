namespace Voluntro.Platform.Domain;

/// <summary>The whitespace convention for free text: a whitespace-only value counts as missing, and what is stored is trimmed.</summary>
internal static class Text
{
    /// <summary><see langword="null"/> for null, empty or whitespace-only; otherwise the value trimmed.</summary>
    public static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
