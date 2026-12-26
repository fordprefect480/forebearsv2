using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Works out how old someone was. If only a year is known for the birth or the event, the age can be a year out.
/// If one of the dates is itself approximate, it can be further out.
/// </summary>
public static class AgeCalculator
{
    /// <summary>Allows one approximate date, which can be ten years out either way, but not two.</summary>
    private const int LargestUsefulSpread = 22;

    /// <summary>A greater age means that one of the dates was recorded wrongly.</summary>
    private const int GreatestPossibleAge = 120;

    /// <summary>Returns the age on the date, or when a period began. Null if no useful age can be given.</summary>
    public static int? FindAge(EventDate birth, EventDate date)
    {
        if (birth.Start is not { } born || date.Start is not { } happened)
        {
            return null;
        }

        var youngest = CountFullYears(born.Last, happened.First);
        var oldest = CountFullYears(born.First, happened.Last);
        var years = CountFullYears(FindMiddle(born), FindMiddle(happened));
        return years is < 1 or > GreatestPossibleAge || oldest - youngest > LargestUsefulSpread ? null : years;
    }

    private static int CountFullYears(DateOnly from, DateOnly to) =>
        to.Year - from.Year - ((to.Month, to.Day).CompareTo((from.Month, from.Day)) < 0 ? 1 : 0);

    /// <summary>Rounds up, so that the middle of a year is 2 July in leap years too.</summary>
    private static DateOnly FindMiddle(DayRange range) =>
        range.First.AddDays((range.Last.DayNumber - range.First.DayNumber + 1) / 2);
}
