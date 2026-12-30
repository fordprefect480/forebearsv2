using System.Text.RegularExpressions;

namespace Forebears.Generator.Site;

/// <summary>Turns the web addresses in notes and sources into links to those sites.</summary>
public static partial class ExternalLinks
{
    private const int LongestShown = 60;

    /// <summary>The text as safe HTML, with a link for each address.</summary>
    public static Html Render(string text)
    {
        var parts = new List<Html>();
        var position = 0;
        foreach (var (start, length) in FindAddresses(text))
        {
            parts.Add(Html.Of($"{text[position..start]}"));
            parts.Add(RenderLink(text.Substring(start, length)));
            position = start + length;
        }

        parts.Add(Html.Of($"{text[position..]}"));
        return Html.Join(parts);
    }

    /// <summary>How many characters readers see, which is fewer if a long address is shortened.</summary>
    public static int MeasureShown(string text) =>
        text.Length - FindAddresses(text).Sum(address => address.Length - Shorten(text.Substring(address.Start, address.Length)).Length);

    public static IEnumerable<(int Start, int Length)> FindAddresses(string text) => Address().Matches(text)
        .Select(match => (match.Index, TrimEnd(match.Value).Length))
        .Where(address => IsWebAddress(AddScheme(text.Substring(address.Index, address.Length))));

    /// <summary>
    /// The site tells browsers never to say which page a reader came from, and "noopener noreferrer" repeats it here.
    /// </summary>
    private static Html RenderLink(string address)
    {
        var shown = Shorten(address);
        return Html.Of($"""<a class="external{(shown == address ? "" : " shortened")}" href="{AddScheme(address)}" target="_blank" rel="noopener noreferrer">{shown}<span class="for-screen-readers"> (opens another site in a new tab)</span></a>""");
    }

    private static string Shorten(string address)
    {
        if (address.Length <= LongestShown)
        {
            return address;
        }

        var withoutScheme = Scheme().Replace(address, "");
        return withoutScheme.Length <= LongestShown ? withoutScheme : $"{withoutScheme[..(LongestShown - 1)]}…";
    }

    private static string AddScheme(string address) => Scheme().IsMatch(address) ? address : $"https://{address}";

    private static bool IsWebAddress(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is ("http" or "https") && uri.Host.Contains('.');

    /// <summary>Leaves out punctuation that belongs to the sentence, but keeps the bracket in "/wiki/Ashford_(town)".</summary>
    private static string TrimEnd(string address)
    {
        while (address.Length > 0 && (".,;:!?'’*".Contains(address[^1]) || IsUnopened(address, '(', ')') || IsUnopened(address, '[', ']')))
        {
            address = address[..^1];
        }

        return address;
    }

    private static bool IsUnopened(string address, char open, char close) =>
        address[^1] == close && address.Count(character => character == close) > address.Count(character => character == open);

    [GeneratedRegex("""(?<![\w@/.])(https?://|www\.)[^\s<>"“”]+""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Address();

    [GeneratedRegex("^https?://", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Scheme();
}
