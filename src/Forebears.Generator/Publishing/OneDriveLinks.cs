using System.Text.RegularExpressions;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Leaves out links to the owner's own files in OneDrive. They are for the owner's research, and could let any reader
/// of the site open those files.
/// </summary>
public static partial class OneDriveLinks
{
    /// <summary>
    /// The text without the links, and without any label or brackets that were only there for them. Returns null if
    /// nothing else is left. Text with no such link is not changed at all.
    /// </summary>
    public static string? RemoveFrom(string? text)
    {
        if (text is null || !Link().IsMatch(text))
        {
            return text;
        }

        var kept = new List<string>();
        var hasRemovedLine = false;
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            if (!Link().IsMatch(line))
            {
                RemoveHeadingOfNothing(line);
                kept.Add(line);
                hasRemovedLine = false;
                continue;
            }

            var rest = Spaces().Replace(EmptyBrackets().Replace(Link().Replace(line, ""), ""), " ");
            rest = SpaceBeforePunctuation().Replace(rest, "$1").TrimEnd();
            if (rest.EndsWith(':') || !rest.Any(char.IsLetterOrDigit))
            {
                hasRemovedLine = true;
            }
            else
            {
                kept.Add(rest);
                hasRemovedLine = false;
            }
        }

        RemoveHeadingOfNothing(nextLine: "");
        var result = string.Join('\n', kept).Trim();
        return result.Length == 0 ? null : result;

        // A heading such as "Newspaper scans:" says nothing once the whole list below it has gone.
        void RemoveHeadingOfNothing(string nextLine)
        {
            if (hasRemovedLine && string.IsNullOrWhiteSpace(nextLine) && kept.Count > 0 && kept[^1].TrimEnd().EndsWith(':'))
            {
                kept.RemoveAt(kept.Count - 1);
            }
        }
    }

    /// <summary>Short links, personal OneDrive, and OneDrive for work, whose addresses have "-my" before "sharepoint.com".</summary>
    [GeneratedRegex("""(https?://|(?<![\w@./-]))([\w-]+\.)*(1drv\.(ms|com)|onedrive\.(com|live\.com)|skydrive\.live\.com|[\w-]+-my\.sharepoint\.com)(?![\w-]|\.\w)([/?#:]([^\s<>"“”]*[^\s<>"“”.,;:!?'’)\]])?)?""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link();

    [GeneratedRegex("""\(\s*\)|\[\s*\]|<\s*>|"\s*"|“\s*”""")]
    private static partial Regex EmptyBrackets();

    [GeneratedRegex("(?<=\\S)[ \\t]{2,}")]
    private static partial Regex Spaces();

    [GeneratedRegex("[ \\t]+([.,;!?)])")]
    private static partial Regex SpaceBeforePunctuation();
}
