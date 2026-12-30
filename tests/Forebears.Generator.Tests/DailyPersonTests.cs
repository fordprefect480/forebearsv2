using System.Diagnostics;
using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Checks who the home pages can introduce, and runs the browser's own choice in Node.</summary>
public sealed class DailyPersonTests
{
    private static readonly PublishedSite Site = Samples.ReadWebsiteFamily().Site;

    private static IReadOnlyList<DailyPerson> Everyone => DailyPeople.Find(Site, null);

    [Fact]
    public void Nobody_living_or_without_a_summary_is_introduced()
    {
        Assert.NotEmpty(Everyone);
        Assert.All(Everyone, entry =>
        {
            Assert.False(entry.Person.IsTreatedAsLiving);
            Assert.NotNull(entry.Person.Summary);
        });
        var living = Site.People.Where(person => person.IsTreatedAsLiving).Select(person => person.Link).ToList();
        var templates = DailyPersonParts.RenderTemplates(Site).ToString();
        Assert.NotEmpty(living);
        Assert.All(living, person => Assert.DoesNotContain(person.Page.Path, templates));
    }

    [Fact]
    public void Each_side_introduces_only_its_own_people() =>
        Assert.All(Site.Lines, line => Assert.All(DailyPeople.Find(Site, line), entry => Assert.Equal(line, entry.Person.Link.Line)));

    [Fact]
    public void Everyone_with_a_photo_takes_turns()
    {
        Assert.Contains(Everyone, entry => entry.Person.Portrait is not null);
        Assert.All(Everyone.Where(entry => entry.Person.Portrait is not null), entry => Assert.True(entry.TakesTurns));
    }

    [Fact]
    public void A_side_with_one_person_introduces_nobody()
    {
        var person = Everyone[0].Person;
        var small = Site with { People = [person] };

        Assert.Empty(DailyPeople.Find(small, person.Link.Line));
        Assert.True(DailyPersonParts.RenderPlace(small, person.Link.Line).IsEmpty);
    }

    [Fact]
    public void Births_and_marriages_with_an_exact_day_are_anniversaries()
    {
        var arthur = Everyone.Single(entry => entry.Person.Link.GrampsId == "I0001");

        Assert.Equal(["3-2 Born", "4-9 Married Beatrice Birch"], arthur.Anniversaries.Select(anniversary => $"{anniversary.Day} {anniversary.WhatHappened}"));
    }

    [Theory]
    [InlineData("About 2 March 1901")]
    [InlineData("March 1901")]
    [InlineData("1901")]
    [InlineData("2 March 1901 (Julian)")]
    [InlineData("Before 2 March 1901")]
    public void Dates_without_a_certain_day_are_not_anniversaries(string date)
    {
        var arthur = Site.FindPerson("I0001");
        var changed = arthur with { Events = arthur.Events.Where(lifeEvent => lifeEvent.IsBirth).Select(birth => birth with { Date = date }).ToList() };
        var site = Site with { People = Site.People.Select(person => person == arthur ? changed : person).ToList() };

        Assert.Empty(DailyPeople.Find(site, null).Single(entry => entry.Person.Link.GrampsId == "I0001").Anniversaries);
    }

    [Fact]
    public void The_home_page_has_one_template_for_each_person()
    {
        var ids = Regex.Matches(HomePage.Render(Site).ToString(), "<template data-meet-sides=\"[^\"]+\".*?<h2>.*?href=\"([^\"]+)\"", RegexOptions.Singleline).Select(match => match.Groups[1].Value).ToList();

        Assert.Equal(Everyone.Select(entry => entry.Person.Link.Page.Path), ids);
    }

    [Theory]
    [InlineData("1", "2026, 2, 2", "a")]
    [InlineData("1", "2026, 5, 9", "c")]
    [InlineData("2", "2026, 5, 9", "d")]
    [InlineData("everyone", "2026, 5, 9", "c")]
    [InlineData("everyone", "2027, 5, 9", "d")]
    [InlineData("3", "2026, 5, 9", "undefined")]
    public void Anniversaries_come_first(string side, string date, string expected) =>
        Assert.Equal(expected, RunScript($"String(chooseForDay(people, '{side}', new Date({date}))?.name)"));

    [Fact]
    public void People_take_turns_on_other_days_and_stay_all_day()
    {
        Assert.Equal("true", RunScript("String(chooseForDay(people, '1', new Date(2026, 0, 5, 0, 1)) === chooseForDay(people, '1', new Date(2026, 0, 5, 23, 59)))"));
        Assert.Equal("a b", RunScript("[5, 6].map(day => chooseForDay(people, '1', new Date(2026, 0, day)).name).sort().join(' ')"));
    }

    private static string RunScript(string expression)
    {
        const string People = """
            [
              { name: "a", sides: ["1", "everyone"], turns: ["1", "everyone"], days: ["3-2"] },
              { name: "b", sides: ["1", "everyone"], turns: ["1", "everyone"], days: [] },
              { name: "c", sides: ["1", "everyone"], turns: [""], days: ["6-9"] },
              { name: "d", sides: ["2", "everyone"], turns: ["2"], days: ["6-9"] }
            ]
            """;
        var code = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Site", "assets", "scripts", "daily-choice.js"));
        var start = new ProcessStartInfo("node", ["-p", $"{code}\nconst people = {People};\n{expression}"]) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var node = Process.Start(start)!;
        var output = node.StandardOutput.ReadToEnd().TrimEnd('\n');
        var errors = node.StandardError.ReadToEnd();
        node.WaitForExit();
        Assert.True(node.ExitCode == 0, errors);
        return output;
    }
}
