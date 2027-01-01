using System.Text.RegularExpressions;

namespace Forebears.Generator.Publishing;

/// <summary>Dates in fewer words. The person's timeline has them in full.</summary>
public static partial class YearText
{
    private const string MonthNames = "January|February|March|April|May|June|July|August|September|October|November|December";

    private const string InOr = "in or ";

    /// <summary>Leaves out days and months. Any doubt stays, as in "about 1841".</summary>
    public static string Shorten(string dates)
    {
        var years = DayAndMonthBeforeYear().Replace(dates, "");

        // Anything left over, as in "3 May to 5 May 1900", would no longer make sense.
        return MonthName().IsMatch(years) ? dates : YearsOnEachSide().Replace(years, "$1–$2");
    }

    /// <summary>
    /// Returns, for example, "1901–1970" or "2 March 1901 – 1970". The dash has spaces if either side is more than a year.
    /// Only lifespans have a dash. An estimate such as "1892 to 1896" has words, so that it does not look like one.
    /// </summary>
    public static string JoinLifespan(string birth, string death) => YearsOnEachSide().Replace($"{birth} – {death}", "$1–$2");

    /// <summary>Returns only years and words such as "about" or "before". Null if anything else, such as a day or month, would be left.</summary>
    public static string? ShortenSafely(string? date)
    {
        if (date is null || Shorten(date).Trim() is var years && !OnlyYears().IsMatch(years))
        {
            return null;
        }

        // "After 14 March 1990" could still be in 1990, so "after 1990" would be wrong.
        return years != date.Trim() && BeforeOrAfter().IsMatch(years) ? $"{InOr}{char.ToLowerInvariant(years[0])}{years[1..]}" : years;
    }

    /// <summary>Whether a date says no more than <see cref="ShortenSafely"/> would.</summary>
    public static bool HasOnlyYears(string date) =>
        OnlyYears().IsMatch(date.StartsWith(InOr, StringComparison.OrdinalIgnoreCase) ? date[InOr.Length..] : date);

    /// <summary>Returns, for example, "in 1927" or "in about 1927". Null if the date is anything less simple.</summary>
    public static string? DescribeWhen(string? date) => FindSingleYear(date) is { } year ? $"in {year}" : null;

    /// <summary>Returns, for example, "1927" or "about 1927". Null if the date is anything less simple.</summary>
    public static string? FindSingleYear(string? date) =>
        date is not null && Shorten(date) is var year && SingleYear().IsMatch(year) ? year.ToLowerInvariant() : null;

    /// <summary>Makes a date suit the middle of a sentence: "from 1907 to 1914", but still "April 1927".</summary>
    public static string ContinueSentence(string date) =>
        date.Length == 0 || MonthName().Match(date) is { Success: true, Index: 0 } ? date : char.ToLowerInvariant(date[0]) + date[1..];

    [GeneratedRegex($@"\b(\d{{1,2}} )?({MonthNames}) (?=\d{{3,4}}\b)")]
    private static partial Regex DayAndMonthBeforeYear();

    [GeneratedRegex(@"^(?=.*\d)(\b(about|before|after|between|and|from|to|estimated|calculated|est|calc|\d{4})\b|[ .,()])+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OnlyYears();

    [GeneratedRegex("^(before|after) ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BeforeOrAfter();

    [GeneratedRegex($@"\b({MonthNames})\b")]
    private static partial Regex MonthName();

    [GeneratedRegex(@"^(\d+) – (\d+)$")]
    private static partial Regex YearsOnEachSide();

    [GeneratedRegex(@"^(About )?\d{3,4}$", RegexOptions.IgnoreCase)]
    private static partial Regex SingleYear();
}
