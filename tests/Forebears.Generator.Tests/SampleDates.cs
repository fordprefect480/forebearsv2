using System.Globalization;
using System.Xml.Linq;
using Forebears.Generator.Gramps;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Tests;

/// <summary>Lets a test give a date in words, such as "About 2 March 1901", and have it as if it was read from Gramps.</summary>
internal static class SampleDates
{
    public static PublishedDate Publish(string words) => ReadFromGramps(words) is var date ? new PublishedDate(date.Text, date.Written) : null!;

    /// <summary>Anything that is not worded as the site would word it becomes a date that is only text.</summary>
    public static EventDate ReadFromGramps(string words)
    {
        var isEstimated = words.EndsWith(" (est.)", StringComparison.Ordinal);
        var rest = (isEstimated ? words[..^" (est.)".Length] : words).Split(' ', 2);
        var element = rest switch
        {
            ["Between" or "between", var days] when Split(days, " and ") is var (first, last) => new XElement("daterange", new XAttribute("start", first), new XAttribute("stop", last)),
            ["From" or "from", var days] when Split(days, " to ") is var (first, last) => new XElement("datespan", new XAttribute("start", first), new XAttribute("stop", last)),
            [var modifier, var day] when modifier.ToLowerInvariant() is "about" or "before" or "after" or "from" or "to" && ReadDay(day) is { } value =>
                new XElement("dateval", new XAttribute("val", value), new XAttribute("type", modifier.ToLowerInvariant())),
            _ when ReadDay(string.Join(' ', rest)) is { } value => new XElement("dateval", new XAttribute("val", value)),
            _ => new XElement("datestr", new XAttribute("val", words)),
        };
        if (isEstimated && element.Name != "datestr")
        {
            element.Add(new XAttribute("quality", "estimated"));
        }

        return GrampsDateReader.ReadFrom(new XElement("event", element))!;
    }

    private static (string First, string Last)? Split(string days, string word) =>
        days.Split(word) is [var first, var last] && ReadDay(first) is { } start && ReadDay(last) is { } stop ? (start, stop) : null;

    private static string? ReadDay(string day) => new[] { ("yyyy", "yyyy"), ("MMMM yyyy", "yyyy-MM"), ("d MMMM yyyy", "yyyy-MM-dd") }
        .Select(format => DateOnly.TryParseExact(day, format.Item1, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date.ToString(format.Item2, CultureInfo.InvariantCulture) : null)
        .FirstOrDefault(value => value is not null);
}
