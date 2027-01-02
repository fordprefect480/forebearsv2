using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Tests;

/// <summary>Checks which occupation introduces someone.</summary>
public sealed class OccupationChooserTests
{
    /// <param name="records">Each record's years and text, such as "1901 Clerk", "1901-1910 Clerk", "1901~1910 Clerk" for between two years, or "? Clerk" for no date.</param>
    [Theory]
    // Periods
    [InlineData("1900-1905 Clerk; 1905-1930 Farmer", "Farmer")]
    [InlineData("1900-1930 Farmer; 1931-1932 Clerk; 1933-1934 Clerk; 1935-1936 Clerk", "Farmer")]
    [InlineData("1900-1910 Clerk; 1900-1910 clerk; 1910-1925 Farmer", "Farmer")]
    // Single dates reach to the next record of the same work, or halfway to one of other work
    [InlineData("1901 Clerk; 1911 Farmer; 1921 Farmer; 1931 Gardener", "Farmer")]
    [InlineData("1890 Apprentice; 1900 Baker; 1910 Baker; 1915 Porter; 1916 Porter; 1917 Porter; 1918 Retired", "Baker")]
    // The last work goes on until someone is 65 or dies
    [InlineData("1900-1904 Apprentice; 1910 Manager", "Manager", 1885, 1960)]
    [InlineData("1900-1904 Apprentice; 1910 Manager", "Apprentice", 1885, 1910)]
    [InlineData("1910 Farmer; 1920 Farmer; 1945 Caretaker", "Farmer", 1880, 1975)]
    // Something that is not an occupation still shows that the one before had ended
    [InlineData("1900-1910 Clerk; 1911 Farmer; 1913 Retired", "Clerk", 1880, 1940)]
    // Work beside a longer period does not take its time
    [InlineData("1900-1930 Farmer; 1910 Postman", "Farmer")]
    // With nothing to measure, the one recorded most often, and then the later one
    [InlineData("? Clerk; ? Farmer; ? farmer", "Farmer")]
    [InlineData("1905 Farmer; 1900 Clerk", "Farmer")]
    [InlineData("1900-1940 Widow; 1905 Dressmaker", "Dressmaker")]
    [InlineData("1895 Farmer; 1900 Farmer; 1905 Married; 1910 Married; 1915 Clerk; 1916 Retired", "Farmer")]
    [InlineData("1900 Teacher; 1902 Resigned as Head Teacher; 1950 Received a letter of thanks", "Teacher")]
    // A range of years counts in full, but never from before someone could have worked
    [InlineData("1952~1967 Trainee; 1952~1967 Technician; 1967~1986 Technician; 1987 Manager", "Technician", 1925, 2000)]
    [InlineData("1819~1848 Porter; 1850 Labourer", "Labourer", 1819, 1911)]
    [InlineData("1900 Retired", null)]
    public void The_occupation_held_for_longest_is_chosen(string records, string? expected, int? birth = null, int? death = null)
    {
        var events = records.Split("; ").Select(record => record.Split(' ', 2)).Select(parts => Work(parts[1], parts[0])).ToList();
        if (birth is { } birthYear)
        {
            events.Insert(0, Event("Birth", birthYear) with { IsBirth = true });
        }

        if (death is { } deathYear)
        {
            events.Add(Event("Death", deathYear) with { IsDeath = true });
        }

        Assert.Equal(expected, OccupationChooser.FindLongest(events));
    }

    private static PublishedEvent Work(string text, string when)
    {
        if (when == "?")
        {
            return new(EventKind.Occupation, "Occupation", null, null, null, text, []);
        }

        var years = when.Split('-', '~').Select(int.Parse).ToList();
        var work = Event("Occupation", years[0]) with { Description = text };
        return when.Contains('~') ? work with { Date = SampleDates.Publish($"Between {years[0]} and {years[1]}"), Start = new DayRange(YearOf(years[0]).First, YearOf(years[1]).Last) }
            : years.Count > 1 ? work with { End = YearOf(years[1]) }
            : work;
    }

    private static PublishedEvent Event(string title, int year) => new(EventKinds.Find(title), title, null, SampleDates.Publish($"{year}"), null, null, []) { Year = year, Start = YearOf(year) };

    private static DayRange YearOf(int year) => new(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
}
