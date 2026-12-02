using System.Buffers;
using System.Globalization;
using System.Text;

namespace Voluntro.Platform.Domain;

/// <summary>
/// Conventions for text: a whitespace-only value counts as missing, what is stored is trimmed, and a value that must
/// read as what it is (an email address, a URL) can't hold characters a reader doesn't see.
/// </summary>
internal static class Text
{
    /// <summary><see langword="null"/> for null, empty or whitespace-only; otherwise the value trimmed.</summary>
    public static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Whether the value holds whitespace, a control character, an invisible format character (Unicode <c>Cf</c>:
    /// U+200B zero-width space, U+202E right-to-left override, the tag characters, …) or a lone surrogate.
    /// </summary>
    /// <remarks>
    /// Checked by code point: some format characters lie outside the BMP, and a <see langword="char"/> holds only
    /// half of one, whose category is <see cref="UnicodeCategory.Surrogate"/>.
    /// </remarks>
    public static bool HasHiddenCharacter(string value)
    {
        var rest = value.AsSpan();

        while (!rest.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(rest, out var rune, out var consumed) != OperationStatus.Done
                || Rune.IsWhiteSpace(rune)
                || Rune.IsControl(rune)
                || Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format)
            {
                return true;
            }

            rest = rest[consumed..];
        }

        return false;
    }
}
