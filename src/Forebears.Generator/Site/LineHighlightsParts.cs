using System.Globalization;
using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>The people and the numbers on the home page of one side of the family.</summary>
public static partial class LineHighlightsParts
{
    private const string MonthNames = "January|February|March|April|May|June|July|August|September|October|November|December";

    /// <summary>
    /// Each person has a bar from birth to death, on a scale of years that they all share. The bars only repeat the
    /// years beside the names, so screen readers skip them.
    /// </summary>
    public static Html RenderPeople(LineHighlights highlights, int currentYear)
    {
        if (highlights.People.Count == 0)
        {
            return Html.Empty;
        }

        var scale = YearScale.Covering(highlights.People.SelectMany(person => new[] { person.BirthYear, person.DeathYear }).OfType<int>().ToList(), currentYear);
        var hasPortraits = highlights.People.Any(person => person.Person.Portrait is not null);
        return Html.Of($"""
            <section>
            <h2>People to read about</h2>
            <p>The people with the most events, photos, notes and sources.</p>
            <div class="lives{(hasPortraits ? " with-portraits" : "")}" style="--steps: {scale.StepCount}">
            <p class="life-years" aria-hidden="true">{Html.Each(scale.RoundYears, year => Html.Of($"""<span{(year == scale.LastYear ? Html.Of($" class=\"scale-end\"") : Html.Empty)} style="--at: {scale.FindPosition(year)}">{year}</span>"""))}</p>
            <ul>
            {Html.Each(highlights.People, person => RenderPerson(person, scale))}
            </ul>
            </div>
            </section>
            """);
    }

    private static Html RenderPerson(FeaturedPerson featured, YearScale scale)
    {
        var person = featured.Person;
        var from = featured.BirthYear ?? featured.DeathYear!.Value;
        var to = featured.DeathYear ?? from;
        return Html.Of($"""
            <li class="life">
            <div class="life-name">{PageParts.RenderPersonLink(person.Link, "")}{Html.IfAny(person.Link.Dates, dates => Html.Of($"<p>{ShortenToYears(dates)}</p>"))}</div>
            <div class="life-span" aria-hidden="true"><span class="{(to > from ? "life-bar" : "life-dot")}" style="--from: {scale.FindPosition(from)}; --to: {scale.FindPosition(to)}"></span></div>
            {Html.IfAny(person.Portrait, portrait => Html.Of($"""<img src="{PageParts.PortraitPath(portrait, "")}" width="{portrait.Width}" height="{portrait.Height}" loading="lazy" alt="">"""))}
            </li>

            """);
    }

    /// <summary>
    /// Leaves out days and months, so that each person's dates fit on one line. Any doubt stays, as in "about 1841".
    /// The person's own page has the full dates.
    /// </summary>
    public static string ShortenToYears(string dates)
    {
        var years = DayAndMonthBeforeYear().Replace(dates, "");

        // Anything left over, as in "3 May to 5 May 1900", would no longer make sense.
        return MonthName().IsMatch(years) ? dates : years;
    }

    [GeneratedRegex($@"\b(\d{{1,2}} )?({MonthNames}) (?=\d{{3,4}}\b)")]
    private static partial Regex DayAndMonthBeforeYear();

    [GeneratedRegex($@"\b({MonthNames})\b")]
    private static partial Regex MonthName();

    public static Html RenderNumbers(LineHighlights highlights)
    {
        var numbers = Html.Join(
        [
            RenderNumber("People on this side", highlights.PersonCount.ToString(CultureInfo.InvariantCulture), Html.Empty),
            Html.IfAny(highlights.EarliestBirth, birth => RenderNumber("Earliest birth", birth.Date, PageParts.RenderPersonLink(birth.Person, ""))),
            Html.IfAny(highlights.LongestLife, life => RenderNumber("Longest life", life.Age == 1 ? "1 year" : $"{life.Age} years", PageParts.RenderPersonLink(life.Person, ""))),
            Html.IfAny(highlights.LargestFamily, family => RenderNumber("Largest family", $"{family.ChildCount} children", PageParts.RenderLink(family.Page, ""))),
            Html.IfAny(highlights.BusiestPlace, place => RenderNumber("Place with the most events", $"{place.EventCount} events", PageParts.RenderLink(place.Page, ""))),
            highlights.FirstNames.Count == 0 ? Html.Empty : RenderNumber(
                highlights.FirstNames.Count == 1 ? "Most common first name" : "Most common first names",
                highlights.FirstNames[0].Name,
                Html.Of($"{string.Join(", ", highlights.FirstNames.Select(name => $"{name.Name} ({name.Count})"))}")),
        ]);
        return highlights.PersonCount == 0 ? Html.Empty : Html.Of($"""
            <section>
            <h2>The family in numbers</h2>
            <dl class="numbers">
            {numbers}
            </dl>
            </section>
            """);
    }

    private static Html RenderNumber(string label, string value, Html detail) => Html.Of($"""
        <div>
        <dt>{label}</dt>
        <dd class="number">{value}</dd>
        {(detail.IsEmpty ? Html.Empty : Html.Of($"<dd>{detail}</dd>"))}
        </div>

        """);
}
