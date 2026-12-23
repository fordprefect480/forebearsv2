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

        return modifier switch
        {
            null or "about" => new EventDate(text, earliest, latest),
            "before" or "to" => new EventDate(text, null, latest),
            "after" or "from" => new EventDate(text, earliest, null),
            _ => new EventDate(text, null, null, $"\"{modifier}\" dates are not supported"),
        };
    }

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
        var value = element.Name.LocalName is "daterange" or "datespan"
            ? $"{(string?)element.Attribute("start")} to {(string?)element.Attribute("stop")}"
            : (string?)element.Attribute("val") ?? "";
        var words = new[] { (string?)element.Attribute("quality"), (string?)element.Attribute("type"), value };
        return string.Join(" ", words.Where(word => !string.IsNullOrEmpty(word)));
    }

    [GeneratedRegex(@"^(?<year>\d{1,4})(-(?<month>\d{1,2})(-(?<day>\d{1,2}))?)?$", RegexOptions.CultureInvariant)]
    private static partial Regex DatePattern();
}
