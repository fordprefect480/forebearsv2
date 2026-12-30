using System.Text.RegularExpressions;

namespace Forebears.Generator.Publishing;

/// <summary>Dates in fewer words. The person's timeline has them in full.</summary>
public static partial class YearText
{
    private const string MonthNames = "January|February|March|April|May|June|July|August|September|October|November|December";

    /// <summary>Leaves out days and months. Any doubt stays, as in "about 1841".</summary>
    public static string Shorten(string dates)
    {
        var years = DayAndMonthBeforeYear().Replace(dates, "");

        // Anything left over, as in "3 May to 5 May 1900", would no longer make sense.
        return MonthName().IsMatch(years) ? dates : years;
    }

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

    [GeneratedRegex($@"\b({MonthNames})\b")]
    private static partial Regex MonthName();

    [GeneratedRegex(@"^(About )?\d{3,4}$", RegexOptions.IgnoreCase)]
    private static partial Regex SingleYear();
}
