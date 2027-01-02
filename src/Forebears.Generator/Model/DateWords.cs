using System.Globalization;

namespace Forebears.Generator.Model;

/// <summary>Puts dates into words, in the form that suits the middle of a sentence.</summary>
public static class DateWords
{
    /// <summary>Such as "14 March 1950", "about May 1907" or "between 1892 and 1896 (est.)".</summary>
    public static string InFull(WrittenDate date) => Join(date.Form, DescribeDay(date.First), DescribeDay(date.Last), date.IsEstimated);

    /// <summary>For after "Born" or "died", where "1892 to 1896 (est.)" reads better than "between".</summary>
    public static string AfterBornOrDied(WrittenDate date) => date.Form == DateForm.Between
        ? $"{DescribeDay(date.First)} to {DescribeDay(date.Last)}{MarkEstimate(date.IsEstimated)}"
        : InFull(date);

    /// <summary>Whether it would be unclear beside another date without "Born" or "died", as in "1901 to 1970".</summary>
    public static bool NeedsBornOrDied(WrittenDate date) => date.Form == DateForm.Between || date.IsEstimated || !date.HasYears;

    /// <summary>Only the years, in the fewest letters, such as "c. 1850" or "1892–1896". A range, or "before" a year, already shows that it is an estimate.</summary>
    public static string InFewLetters(WrittenDate date)
    {
        var years = date.WithYearsOnly() with { Quality = DateQuality.Recorded };
        var (first, last) = (DescribeDay(years.First), DescribeDay(years.Last));
        return date.Form switch
        {
            DateForm.On or DateForm.About => date.IsEstimated || date.Form == DateForm.About ? $"c. {first}" : first,
            DateForm.Between => $"{first}–{last}",
            DateForm.Period => $"from {first}–{last}",
            _ => InFull(years),
        };
    }

    /// <param name="last">Used only if the form has two dates.</param>
    public static string Join(DateForm form, string first, string last, bool isEstimated)
    {
        var words = form switch
        {
            // "(est.)" already says "about".
            DateForm.About when !isEstimated => $"about {first}",
            DateForm.Before => $"before {first}",
            DateForm.After => $"after {first}",
            DateForm.From => $"from {first}",
            DateForm.To => $"to {first}",
            DateForm.Between => $"between {first} and {last}",
            DateForm.Period => $"from {first} to {last}",
            _ => first,
        };
        return words + MarkEstimate(isEstimated);
    }

    private static string MarkEstimate(bool isEstimated) => isEstimated ? " (est.)" : "";

    private static string DescribeDay(WrittenDay? date)
    {
        var year = date?.Year?.ToString(CultureInfo.InvariantCulture);
        if (date?.Month is not { } month)
        {
            return year ?? "an unknown date";
        }

        var day = date.Value.Day is { } number ? string.Create(CultureInfo.InvariantCulture, $"{number} ") : "";
        return $"{day}{CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month)} {year ?? "(year not known)"}";
    }
}
