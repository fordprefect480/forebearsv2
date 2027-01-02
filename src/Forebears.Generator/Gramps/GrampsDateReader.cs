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
        if (element.Name.LocalName == "datestr")
        {
            return new EventDate((string?)element.Attribute("val") ?? "", null, null, "it is written as free text");
        }

        var isSingleDate = element.Name.LocalName == "dateval";
        var startText = (string?)element.Attribute(isSingleDate ? "val" : "start") ?? "";
        var stopText = isSingleDate ? null : (string?)element.Attribute("stop") ?? "";
        var modifier = (string?)element.Attribute("type");
        var quality = (string?)element.Attribute("quality") switch
        {
            null => DateQuality.Recorded,
            "calculated" => DateQuality.Calculated,
            _ => DateQuality.Estimated,
        };
        if (FindForm(element.Name.LocalName, modifier) is not { } form)
        {
            return new EventDate($"{modifier} {startText}", null, null, $"\"{modifier}\" dates are not supported");
        }

        var calendar = (string?)element.Attribute("cformat") ?? "Gregorian";
        var isOtherCalendar = calendar is not ("Gregorian" or "Julian");
        if (isOtherCalendar || ReadWrittenDay(startText) is not { } first || (stopText is not null && ReadWrittenDay(stopText) is null))
        {
            // Month names differ between calendars, so these keep the recorded numbers.
            var recorded = DateWords.Join(form, startText, stopText ?? "", quality != DateQuality.Recorded);
            var text = $"{recorded}{(isOtherCalendar ? $" ({calendar} calendar)" : "")}";
            return new EventDate(text, null, null, isOtherCalendar ? $"it uses the {calendar} calendar" : "its year is missing or the date does not exist");
        }

        var writtenDate = new WrittenDate(form, first, stopText is null ? null : ReadWrittenDay(stopText), quality);
        return FindLimits(element, writtenDate, startText, stopText, calendar);
    }

    private static EventDate FindLimits(XElement element, WrittenDate writtenDate, string startText, string? stopText, string calendar)
    {
        var text = DateWords.InFull(writtenDate);
        var readStart = ReadDays(startText, calendar);
        var readStop = stopText is null ? readStart : ReadDays(stopText, calendar);
        if (readStart is not { } start || readStop is not { } stop)
        {
            return new EventDate(text, null, null, "its year is missing or the date does not exist") { Written = writtenDate };
        }

        var isApproximate = writtenDate.Form == DateForm.About || writtenDate.IsEstimated;
        // Old-style years and dual dates can differ from the modern year by one.
        var hasShiftedYear = (string?)element.Attribute("dualdated") == "1" || element.Attribute("newyear") is not null;
        var margin = (isApproximate ? MarginInYearsForApproximateDates : 0) + (hasShiftedYear ? 1 : 0);

        var written = new DayRange(start.First, stop.Last);
        var (earliest, latest) = written.Widen(margin);

        var isPeriod = writtenDate.Form == DateForm.Period;
        var date = writtenDate.Form switch
        {
            DateForm.Before or DateForm.To => new EventDate(text, null, latest),
            DateForm.After or DateForm.From => new EventDate(text, earliest, null),
            _ => new EventDate(text, earliest, latest)
            {
                Start = (isPeriod ? start : written).Widen(margin),
                End = isPeriod ? stop.Widen(margin) : null,
                WrittenStart = isPeriod ? start : written,
                WrittenEnd = isPeriod ? stop : null,
            },
        };
        return date with { Written = writtenDate, Year = writtenDate.First.Year };
    }

    /// <summary>Gramps also writes "from" and "to", although its definition of the format leaves them out.</summary>
    private static DateForm? FindForm(string elementName, string? modifier) => (elementName, modifier) switch
    {
        ("daterange", _) => DateForm.Between,
        ("datespan", _) => DateForm.Period,
        (_, null) => DateForm.On,
        (_, "about") => DateForm.About,
        (_, "before") => DateForm.Before,
        (_, "after") => DateForm.After,
        (_, "from") => DateForm.From,
        (_, "to") => DateForm.To,
        _ => null,
    };

    /// <summary>
    /// Returns null if it cannot be read. Gramps writes "????" for a year that is not known, as in "????-03-02", and nothing
    /// at all for one end of a period that is not.
    /// </summary>
    private static WrittenDay? ReadWrittenDay(string value)
    {
        if (value.Length == 0)
        {
            return default(WrittenDay);
        }

        var match = DatePattern().Match(value);
        if (!match.Success)
        {
            return null;
        }

        var (year, month, day) = (ParseOptionalNumber(match.Groups["year"]), ParseOptionalNumber(match.Groups["month"]), ParseOptionalNumber(match.Groups["day"]));
        return month is < 1 or > 12
            ? new WrittenDay(year == 0 ? null : year, null, null)
            : new WrittenDay(year == 0 ? null : year, month, day == 0 ? null : day);
    }

    /// <summary>Returns the first and last modern-calendar days covered by a year, month or day.</summary>
    private static DayRange? ReadDays(string? value, string calendarName)
    {
        var match = DatePattern().Match(value ?? "");
        if (!match.Success)
        {
            return null;
        }

        var year = ParseOptionalNumber(match.Groups["year"]);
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
            return new DayRange(ToModernDate(calendar, year, firstMonth, firstDay), ToModernDate(calendar, year, lastMonth, lastDay));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static int ParseOptionalNumber(Group group) =>
        int.TryParse(group.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;

    private static DateOnly ToModernDate(Calendar calendar, int year, int month, int day) =>
        DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));

    [GeneratedRegex(@"^(?<year>\d{1,4}|\?{4})(-(?<month>\d{1,2}|\?\?)(-(?<day>\d{1,2}))?)?$", RegexOptions.CultureInvariant)]
    private static partial Regex DatePattern();
}
