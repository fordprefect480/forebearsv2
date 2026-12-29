using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Checks the people and numbers on the home page of each side of the invented website.</summary>
public sealed class LineHighlightsTests
{
    private static readonly PublishedSite Site = Samples.ReadWebsiteFamily().Site;

    private static LineHighlights Ashford => LineHighlights.Find(Site, Site.Lines[0]);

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
        Assert.True(LineHighlightsParts.RenderPeople(birch).IsEmpty);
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
            return Regex.Matches($"{LineHighlightsParts.RenderPeople(highlights)}{LineHighlightsParts.RenderNumbers(highlights)}", "href=\"([^\"]+)\"").Select(match => match.Groups[1].Value);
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
    [InlineData(1870, 1970, 1850, 50, 3)]
    [InlineData(1901, 1935, 1900, 10, 4)]
    [InlineData(1900, 1900, 1900, 10, 1)]
    [InlineData(1540, 1980, 1500, 250, 2)]
    public void The_scale_uses_few_round_years(int first, int last, int firstYear, int step, int stepCount)
    {
        var scale = YearScale.Covering([first, last]);

        Assert.Equal(new YearScale(firstYear, step, stepCount), scale);
        Assert.InRange(scale.Years.Last(), last, int.MaxValue);
        Assert.Equal("1", scale.FindPosition(scale.Years.Last()));
    }
}
