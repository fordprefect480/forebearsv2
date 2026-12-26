namespace Forebears.Generator.Model;

/// <summary>The outer limits of a recorded date. A null limit means the record does not give one.</summary>
/// <param name="Text">The date in words.</param>
/// <param name="Problem">Why the date could not be used, or null if it was understood.</param>
public sealed record EventDate(string Text, DateOnly? Earliest, DateOnly? Latest, string? Problem = null)
{
    /// <summary>The first year written in the record, or null if it has no usable year.</summary>
    public int? Year { get; init; }

    /// <summary>
    /// Sorts by the date as written. The limits would not do, because "about 1927" can mean as early as 1917.
    /// When dates begin together, the longest period comes first, so that a timeline can show the others within it.
    /// </summary>
    public (int Year, int DayOfYear, int LongestFirst) RecordedOrder =>
        (Year ?? int.MaxValue, (Earliest ?? Latest)?.DayOfYear ?? 0, -(WrittenEnd?.Last.DayNumber ?? 0));

    /// <summary>
    /// The wording to use after "Born" or "died", such as "1881 to 1900 (est.)". Null if the usual text is clear
    /// in a pair such as "1901 to 1970".
    /// </summary>
    public string? TextAfterBornOrDied { get; init; }

    /// <summary>When it happened or, for a period, when it began. Null if either limit is missing.</summary>
    public DayRange? Start { get; init; }

    /// <summary>When a period ended. Null for anything that is not a period.</summary>
    public DayRange? End { get; init; }

    /// <summary>The same as <see cref="Start"/>, but without the extra years allowed for "about" and "estimated".</summary>
    public DayRange? WrittenStart { get; init; }

    /// <summary>The same as <see cref="End"/>, but without the extra years allowed for "about" and "estimated".</summary>
    public DayRange? WrittenEnd { get; init; }
}

/// <summary>The first and last day that something could have happened.</summary>
public readonly record struct DayRange(DateOnly First, DateOnly Last)
{
    public DayRange Widen(int years) => new(First.AddYearsSafely(-years), Last.AddYearsSafely(years));
}

public static class DateOnlyExtensions
{
    /// <summary>Stops at the first or last date that can be stored, instead of failing.</summary>
    public static DateOnly AddYearsSafely(this DateOnly date, int years)
    {
        var year = date.Year + years;
        return year < 1 ? DateOnly.MinValue : year > 9999 ? DateOnly.MaxValue : date.AddYears(years);
    }
}
