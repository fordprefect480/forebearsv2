using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace Forebears.Generator.Publishing;

internal static class TextFormat
{
    [return: NotNullIfNotNull(nameof(text))]
    public static string? CapitaliseFirst(string? text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

    public static string RemoveAccents(string text) => new(text
        .Normalize(NormalizationForm.FormD)
        .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
        .ToArray());
}
