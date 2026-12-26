using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Forebears.Generator.Model;

namespace Forebears.Generator.Gramps;

/// <summary>
/// Works out the earliest and latest day a Gramps date could mean.
/// It errs towards later dates, because an early mistake could publish a living person's details.
/// </summary>
public static partial class GrampsDateReader
{
    private const int MarginInYearsForApproximateDates = 10;

    private static readonly string[] DateElementNames = ["dateval", "daterange", "datespan", "datestr"];

    /// <summary>Reads the date inside an event element, or returns null if it has none.</summary>
    public static EventDate? ReadFrom(XElement parentElement)
    {
        var dateElement = parentElement.Elements().FirstOrDefault(element => DateElementNames.Contains(element.Name.LocalName));
        return dateElement is null ? null : Read(dateElement);
    }

    private static EventDate Read(XElement element)
    {
        var text = Describe(element);
        if (element.Name.LocalName == "datestr")
        {
            return new EventDate(text, null, null, "it is written as free text");
        }

        var calendar = (string?)element.Attribute("cformat") ?? "Gregorian";
        if (calendar is not ("Gregorian" or "Julian"))
        {
            return new EventDate(text, null, null, $"it uses the {calendar} calendar");
        }

        var isSingleDate = element.Name.LocalName == "dateval";
        var start = ReadDay((string?)element.Attribute(isSingleDate ? "val" : "start"), calendar);
        var stop = isSingleDate ? start : ReadDay((string?)element.Attribute("stop"), calendar);
        if (start is null || stop is null)
        {
            return new EventDate(text, null, null, "its year is missing or the date does not exist");
        }

        var modifier = (string?)element.Attribute("type");
        var isApproximate = modifier == "about" || element.Attribute("quality") is not null;
        // Old-style years and dual dates can differ from the modern year by one.
        var hasShiftedYear = (string?)element.Attribute("dualdated") == "1" || element.Attribute("newyear") is not null;
        var margin = (isApproximate ? MarginInYearsForApproximateDates : 0) + (hasShiftedYear ? 1 : 0);

        var earliest = AddYearsSafely(start.Value.First, -margin);
        var latest = AddYearsSafely(stop.Value.Last, margin);

        var isPeriod = element.Name.LocalName == "datespan";
        var date = modifier switch
        {
            null or "about" => new EventDate(text, earliest, latest)
            {
                Start = isPeriod ? new DayRange(earliest, AddYearsSafely(start.Value.Last, margin)) : new DayRange(earliest, latest),
                End = isPeriod ? new DayRange(AddYearsSafely(stop.Value.First, -margin), latest) : null,
                WrittenStart = new DayRange(start.Value.First, isPeriod ? start.Value.Last : stop.Value.Last),
                WrittenEnd = isPeriod ? new DayRange(stop.Value.First, stop.Value.Last) : null,
            },
            "before" or "to" => new EventDate(text, null, latest),
            "after" or "from" => new EventDate(text, earliest, null),
            _ => new EventDate(text, null, null, $"\"{modifier}\" dates are not supported"),
        };
        return date.Problem is not null ? date : date with
        {
            Year = ReadYear((string)element.Attribute(isSingleDate ? "val" : "start")!),
            TextAfterBornOrDied = DescribeAfterBornOrDied(element, text),
        };
    }

    private static int ReadYear(string value) => int.Parse(DatePattern().Match(value).Groups["year"].Value, CultureInfo.InvariantCulture);

    private static string? DescribeAfterBornOrDied(XElement element, string text) =>
        element.Name.LocalName == "daterange" ? $"{DescribeDay(element, "start")} to {DescribeDay(element, "stop")}{DescribeQuality(element)}"
        : element.Attribute("quality") is not null ? text
        : null;

    /// <summary>Readers need to know that a date is not certain, but not whether someone guessed it or worked it out.</summary>
    private static string DescribeQuality(XElement element) => element.Attribute("quality") is null ? "" : " (est.)";

    /// <summary>Returns the first and last modern-calendar days covered by a year, month or day.</summary>
    private static (DateOnly First, DateOnly Last)? ReadDay(string? value, string calendarName)
    {
        var match = DatePattern().Match(value ?? "");
        if (!match.Success)
        {
            return null;
        }

        var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
        var month = ParseOptionalNumber(match.Groups["month"]);
        var day = ParseOptionalNumber(match.Groups["day"]);
        if (month == 0 && day != 0)
        {
            return null;
        }

        Calendar calendar = calendarName == "Julian" ? new JulianCalendar() : new GregorianCalendar();
        try
        {
            var firstMonth = month == 0 ? 1 : month;
            var lastMonth = month == 0 ? 12 : month;
            var firstDay = day == 0 ? 1 : day;
            var lastDay = day == 0 ? calendar.GetDaysInMonth(year, lastMonth) : day;
            return (ToModernDate(calendar, year, firstMonth, firstDay), ToModernDate(calendar, year, lastMonth, lastDay));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static int ParseOptionalNumber(Group group) =>
        group.Success ? int.Parse(group.Value, CultureInfo.InvariantCulture) : 0;

    private static DateOnly ToModernDate(Calendar calendar, int year, int month, int day) =>
        DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));

    private static DateOnly AddYearsSafely(DateOnly date, int years)
    {
        var year = date.Year + years;
        return year < 1 ? DateOnly.MinValue : year > 9999 ? DateOnly.MaxValue : date.AddYears(years);
    }

    private static string Describe(XElement element)
    {
        var calendar = (string?)element.Attribute("cformat");
        var words = element.Name.LocalName switch
        {
            "daterange" => $"between {DescribeDay(element, "start")} and {DescribeDay(element, "stop")}",
            "datespan" => $"from {DescribeDay(element, "start")} to {DescribeDay(element, "stop")}",
            _ => string.Join(" ", new[] { DescribeModifier(element), DescribeDay(element, "val") }.Where(word => !string.IsNullOrEmpty(word))),
        };
        return words + (IsOtherCalendar(element) ? $" ({calendar} calendar)" : "") + DescribeQuality(element);
    }

    /// <summary>Leaves "about" out of an estimated date, because "(est.)" already says it.</summary>
    private static string? DescribeModifier(XElement element) =>
        (string?)element.Attribute("type") is var modifier && modifier == "about" && element.Attribute("quality") is not null ? null : modifier;

    private static string DescribeDay(XElement element, string attributeName)
    {
        var value = (string?)element.Attribute(attributeName) ?? "";
        var match = DatePattern().Match(value);
        // Month names differ between calendars, so other calendars keep the recorded numbers.
        if (!match.Success || IsOtherCalendar(element) || element.Name.LocalName == "datestr")
        {
            return value;
        }

        var month = ParseOptionalNumber(match.Groups["month"]);
        var day = ParseOptionalNumber(match.Groups["day"]);
        var year = match.Groups["year"].Value.TrimStart('0');
        return month is < 1 or > 12
            ? year
            : $"{(day == 0 ? "" : $"{day} ")}{CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month)} {year}".Trim();
    }

    private static bool IsOtherCalendar(XElement element) => (string?)element.Attribute("cformat") is not (null or "Gregorian" or "Julian");

    [GeneratedRegex(@"^(?<year>\d{1,4})(-(?<month>\d{1,2})(-(?<day>\d{1,2}))?)?$", RegexOptions.CultureInvariant)]
    private static partial Regex DatePattern();
}
