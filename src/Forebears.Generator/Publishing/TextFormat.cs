using System.Diagnostics.CodeAnalysis;

namespace Forebears.Generator.Publishing;

internal static class TextFormat
{
    [return: NotNullIfNotNull(nameof(text))]
    public static string? CapitaliseFirst(string? text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
