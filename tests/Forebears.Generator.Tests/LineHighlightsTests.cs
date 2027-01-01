using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Checks the people and numbers on the home page of each side of the invented website.</summary>
public sealed class LineHighlightsTests
{
    private static readonly PublishedSite Site = Samples.ReadWebsiteFamily().Site;

    private static LineHighlights Ashford => LineHighlights.Find(Site, Site.Lines[0]);

    [Theory]
    [InlineData("25 November 1840 – 16 April 1900", "1840–1900")]
    [InlineData("About May 1907 – 1975", "About 1907 – 1975")]
    [InlineData("Born about May 1841, died 2 June 1900 (est.)", "Born about 1841, died 1900 (est.)")]
    [InlineData("Born 1881 to 1900 (est.), died 1950", "Born 1881 to 1900 (est.), died 1950")]
    [InlineData("Born 3 May to 5 May 1900", "Born 3 May to 5 May 1900")]
    [InlineData("Dates not known", "Dates not known")]
    public void Dates_are_shortened_to_years_but_keep_any_doubt(string dates, string expected) =>
        Assert.Equal(expected, YearText.Shorten(dates));

    [Fact]
    public void Featured_people_have_died_and_carry_the_line()
    {
        Assert.All(Site.Lines, line => Assert.All(LineHighlights.Find(Site, line).People, featured =>
        {
            Assert.False(featured.Person.IsTreatedAsLiving);
            Assert.Equal(line, featured.Person.Link.Line);
        }));
    }

    [Fact]
    public void Featured_people_are_in_order_of_birth()
    {
        var years = Ashford.People.Select(featured => featured.BirthYear ?? featured.DeathYear).ToList();

        Assert.Equal(6, years.Count);
        Assert.Equal(years.Order(), years);
        Assert.Contains(Ashford.People, featured => featured.Person.Link.Name == "William Ashford");
    }

    [Fact]
    public void A_line_with_one_person_to_read_about_features_nobody()
    {
        var birch = LineHighlights.Find(Site, Site.Lines[1]);

        Assert.Empty(birch.People);
        Assert.Null(birch.EarliestBirth);
        Assert.True(LineHighlightsParts.RenderPeople(birch, 2026).IsEmpty);
    }

    [Fact]
    public void The_numbers_match_the_rest_of_the_site()
    {
        Assert.Equal(Site.Surnames.Sum(surname => surname.CountPeople(1)), Ashford.PersonCount);
        Assert.Equal("1870", Ashford.EarliestBirth?.Date);
        Assert.Equal("William Ashford", Ashford.EarliestBirth?.Person.Name);
        Assert.Equal(89, Ashford.LongestLife?.Age);
        Assert.Equal(16, Ashford.LargestFamily?.ChildCount);
    }

    [Fact]
    public void Nobody_living_is_named_beside_a_number()
    {
        var living = Site.People.Where(person => person.IsTreatedAsLiving).Select(person => person.Link.Page.Path).ToHashSet();
        var linked = Site.Lines.SelectMany(line =>
        {
            var highlights = LineHighlights.Find(Site, line);
            return Regex.Matches($"{LineHighlightsParts.RenderPeople(highlights, 2026)}{LineHighlightsParts.RenderNumbers(highlights)}", "href=\"([^\"]+)\"").Select(match => match.Groups[1].Value);
        }).ToList();

        Assert.NotEmpty(linked);
        Assert.DoesNotContain(linked, living.Contains);
    }

    [Fact]
    public void First_names_are_counted_when_several_people_share_them()
    {
        var people = new[] { "Mary Ashford", "Mary Ann Ashford", "Unknown Ashford", "Unknown Ashford", "Ashford", "John Ashford" }
            .Select((name, index) => Site.People[0] with
            {
                Link = Site.FindPerson("I0001").Link with { GrampsId = $"N{index}", Name = name },
                Surname = "Ashford",
                HasPublicName = true,
            })
            .ToList();

        var highlights = LineHighlights.Find(Site with { People = people }, Site.Lines[0]);

        Assert.Equal([new NameCount("Mary", 2)], highlights.FirstNames);
    }

    [Theory]
    [InlineData(1870, 1970, 1850, 50, 2000, "1850 1900 1950 2000")]
    [InlineData(1901, 1935, 1900, 10, 1940, "1900 1910 1920 1930 1940")]
    [InlineData(1900, 1900, 1900, 10, 1910, "1900 1910")]
    [InlineData(1540, 1980, 1500, 250, 2000, "1500 1750 2000")]
    [InlineData(1840, 2023, 1800, 100, 2026, "1800 1900 2000")]
    [InlineData(1975, 2020, 1975, 25, 2025, "1975 2000 2025")]
    [InlineData(2026, 2026, 2020, 10, 2026, "2020")]
    [InlineData(2030, 2030, 2030, 10, 2031, "2030")]
    public void The_scale_uses_few_round_years_and_stops_at_the_current_one(int first, int last, int firstYear, int step, int lastYear, string labels)
    {
        var scale = YearScale.Covering([first, last], currentYear: 2026);

        Assert.Equal(new YearScale(firstYear, step, lastYear), scale);
        Assert.Equal(labels, string.Join(' ', scale.RoundYears));
        Assert.Equal("1", scale.FindPosition(lastYear));
    }
}
