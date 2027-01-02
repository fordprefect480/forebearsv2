using System.Globalization;
using System.Text.RegularExpressions;
using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Chooses the occupation that someone had for longest. Most records give only a date, such as a census, so the time is
/// worked out from the records around it. It is used only to choose, and is never shown.
/// </summary>
public static partial class OccupationChooser
{
    private const int LongestText = 45;
    private const int YoungestAge = 12;
    private const int RetirementAge = 65;
    private const double DaysInYear = 365.25;

    /// <summary>What electoral rolls and others wrote in place of an occupation. They say nothing about work.</summary>
    private static readonly HashSet<string> Statuses = new(["Widow", "Widower", "Married", "Unmarried", "Single", "Spinster", "Bachelor", "Unknown"], StringComparer.OrdinalIgnoreCase);

    /// <summary>These are not occupations either, but they show when one had ended or not begun.</summary>
    private static readonly HashSet<string> NotWorking = new(["Scholar", "Student", "Pupil", "None", "Nil", "Unemployed", "No work"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns null if there is no clear occupation.</summary>
    /// <param name="events">Everything on the person's page, with their birth and death.</param>
    public static string? FindLongest(IReadOnlyList<PublishedEvent> events)
    {
        var (begin, end) = FindWorkingLife(events);
        var records = events
            .Where(lifeEvent => lifeEvent is { Kind: EventKind.Occupation, Partner: null, Child: null, Description: not null })
            .Select(lifeEvent => ReadRecord(lifeEvent, begin))
            .Where(record => !Statuses.Contains(record.Text))
            .ToList();
        return records
            .Where(record => record.Text.Length is > 0 and <= LongestText && !NotWorking.Contains(record.Text) && !NewsAboutWork().IsMatch(record.Text) && !Doubt().IsMatch(record.Text))
            .GroupBy(record => record.Text, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => Math.Round(MeasureTotal(group.Select(record => FindTime(record, records, end)).OfType<(double From, double To)>())))
            .ThenByDescending(group => group.Count())
            // Someone's later work is more likely to have been their main one than where they began.
            .ThenByDescending(group => group.Max(record => record.From ?? double.MinValue))
            .FirstOrDefault()?.Key;
    }

    private static Record ReadRecord(PublishedEvent lifeEvent, double? beginning)
    {
        // "Between 1952 and 1967" is how someone who kept the same work for all those years is often recorded.
        var isRange = YearsBetween().Match(lifeEvent.Date ?? "");
        var (from, to) = isRange.Success
            ? (FindDay(null, int.Parse(isRange.Groups["first"].Value, CultureInfo.InvariantCulture)), FindDay(null, int.Parse(isRange.Groups["last"].Value, CultureInfo.InvariantCulture)))
            : (FindDay(lifeEvent.Start, lifeEvent.Year), FindDay(lifeEvent.End, null));

        // A range that was worked out may begin at the person's birth.
        return new Record(lifeEvent.Description!.Trim(), to is not null && from < beginning ? Math.Min(beginning.Value, to.Value) : from, to);
    }

    /// <summary>The middle of the days that a date could mean. Null if it has no year.</summary>
    private static double? FindDay(DayRange? days, int? year) =>
        days is { } range ? (range.First.DayNumber + range.Last.DayNumber) / 2.0
        : year is { } known ? (known - 0.5) * DaysInYear
        : null;

    private static (double? Begin, double? End) FindWorkingLife(IReadOnlyList<PublishedEvent> events)
    {
        var birth = events.FirstOrDefault(lifeEvent => lifeEvent.IsBirth) is { } born ? FindDay(born.Start, born.Year) : null;
        var death = events.FirstOrDefault(lifeEvent => lifeEvent.IsDeath) is { } died ? FindDay(died.Start, died.Year) : null;
        return birth is { } day
            ? (day + (YoungestAge * DaysInYear), Math.Min(day + (RetirementAge * DaysInYear), death ?? double.MaxValue))
            : (null, death);
    }

    /// <summary>A period as recorded. A single date reaches to the next record of the same work, or halfway to one of other work.</summary>
    private static (double From, double To)? FindTime(Record record, IReadOnlyList<Record> all, double? endOfWork)
    {
        if (record.From is not { } day)
        {
            return null;
        }

        if (record.To is { } lastDay)
        {
            return (day, lastDay);
        }

        // Work recorded during a longer period of other work was beside it, and nothing says for how long.
        if (all.Any(other => other.From < day && other.To > day))
        {
            return (day, day);
        }

        var before = all.Where(other => (other.To ?? other.From) < day).OrderByDescending(other => other.To ?? other.From).ThenByDescending(IsSame).FirstOrDefault();
        var after = all.Where(other => other.From > day).OrderBy(other => other.From).ThenByDescending(IsSame).FirstOrDefault();
        var from = before is null ? day : IsSame(before) ? (before.To ?? before.From)!.Value : (day + (before.To ?? before.From)!.Value) / 2;
        var to = after is null ? Math.Max(day, endOfWork ?? day) : IsSame(after) ? after.From!.Value : (day + after.From!.Value) / 2;
        return (from, to);

        bool IsSame(Record other) => string.Equals(other.Text, record.Text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Adds up the days, counting any that overlap only once.</summary>
    private static double MeasureTotal(IEnumerable<(double From, double To)> times)
    {
        var total = 0.0;
        var reached = double.MinValue;
        foreach (var (from, to) in times.OrderBy(time => time.From))
        {
            total += Math.Max(0, to - Math.Max(from, reached));
            reached = Math.Max(reached, to);
        }

        return total;
    }

    /// <param name="From">The day it was recorded or, for a period, when it began.</param>
    /// <param name="To">When a period ended. Null for a single date.</param>
    private sealed record Record(string Text, double? From, double? To);

    /// <summary>Such as "Resigned as Assistant Mistress", "Retired" or "Received a letter of thanks".</summary>
    [GeneratedRegex(@"^(resigned|retired|received|dismissed|left)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NewsAboutWork();

    [GeneratedRegex(@"^between (.* )?(?<first>\d{3,4}) and (.* )?(?<last>\d{3,4})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YearsBetween();

    [GeneratedRegex(@"\?|\b(maybe|possibly|perhaps|probably|unknown)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Doubt();
}
