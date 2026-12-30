using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// "Meet someone" on the home pages. Everyone who can be introduced is in the page once, as a template that browsers
/// do not show. A script copies the right one into each side's home page.
/// </summary>
public static class DailyPersonParts
{
    /// <summary>The empty place on one side's home page. Browsers without JavaScript always show the same person.</summary>
    public static Html RenderPlace(PublishedSite site, FamilyLine? line)
    {
        var people = DailyPeople.Find(site, line);
        return people.Count == 0 ? Html.Empty : Html.Of($"""
            <section class="meet" data-meet="{DescribeSide(line)}" hidden></section>
            {(line is null ? Html.Of($"<noscript><section class=\"meet\">{RenderPerson(people.First(person => person.TakesTurns) with { Anniversaries = [] })}</section></noscript>") : Html.Empty)}
            """);
    }

    /// <summary>One template for each person, however many sides can show them, to keep the page small.</summary>
    public static Html RenderTemplates(PublishedSite site)
    {
        var sidesByPerson = site.Lines.Append<FamilyLine?>(null)
            .SelectMany(line => DailyPeople.Find(site, line).Select(person => (Side: DescribeSide(line), Entry: person)))
            .GroupBy(entry => entry.Entry.Person.Link.GrampsId)
            .ToDictionary(group => group.Key, group => group.ToList());

        // The order of the turns is the order of the templates, so it is the same for every side.
        var people = DailyPeople.Find(site, null).Select(person => person.Person.Link.GrampsId);
        return Html.Each(people, id =>
        {
            var sides = sidesByPerson[id];
            return Html.Of($"""
                <template data-meet-sides="{string.Join(' ', sides.Select(side => side.Side))}" data-meet-turns="{string.Join(' ', sides.Where(side => side.Entry.TakesTurns).Select(side => side.Side))}">{RenderPerson(sides[0].Entry)}</template>

                """);
        });
    }

    private static string DescribeSide(FamilyLine? line) => line?.Number.ToString(CultureInfo.InvariantCulture) ?? "everyone";

    private static Html RenderPerson(DailyPerson entry)
    {
        var person = entry.Person;
        return Html.Of($"""
            <div class="opening {PageLayout.LineClass(person.Link.Line)}">
            <div class="opening-words">
            {Html.Each(entry.Anniversaries, anniversary => Html.Of($"""
            <p class="on-this-day" data-day="{anniversary.Day}">{anniversary.WhatHappened} on this day in {anniversary.Date.Year}</p>

            """))}
            <h2><span class="meet-word">Meet</span> <a href="{person.Link.Page.Path}">{person.Link.Name}</a></h2>
            {Html.IfAny(person.Link.Dates, dates => Html.Of($"""<p class="life-dates">{dates}</p>"""))}
            {Html.IfAny(person.Summary, summary => Html.Of($"""<p class="summary">{summary}</p>"""))}
            </div>
            {Html.IfAny(person.Portrait, portrait => PersonPage.RenderPortrait(portrait, person.Link.Name, ""))}
            </div>
            """);
    }
}
