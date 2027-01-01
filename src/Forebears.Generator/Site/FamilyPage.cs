using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class FamilyPage
{
    private const int LongestLargeWord = 11;
    private const int LongestDatesOnOneLine = 22;

    public static Html Render(PublishedFamily family, PublishedSite site) => PageParts.RenderPage(
        site,
        family.Page,
        family.GrampsId,
        family.Line,
        Html.Of($"{RenderOpening(family, site)}{RenderChildren(family, site)}"),
        [
            new PageSection("timeline", "Timeline", "Timeline", PageParts.RenderTimeline(family.Events, family.Page)),
            new PageSection("notes", "Notes", "Notes", PageParts.RenderNotes(family.Notes)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(family.Photos, family.Page)),
            new PageSection("evidence", "Evidence", "Evidence", PageParts.RenderDocuments(family.Documents)),
        ],
        family.Branches,
        family.HasLivingPartner ? PersonPage.PrivacyStrip : null,
        startsWithTabs: true,
        abovePage: family.Line is null ? null : PageParts.RenderPageLine(family.Line),
        ending: Html.IfAny(family.Next, next => PageParts.RenderNextPerson(next, site, showsPhoto: !family.HasLivingPartner)));

    /// <summary>
    /// The couple, with their marriage between them. The title is hidden because their names, set apart by the
    /// marriage and dates, would not make sense as one heading to a screen reader.
    /// </summary>
    private static Html RenderOpening(PublishedFamily family, PublishedSite site)
    {
        var partners = family.Partners
            .Select(partner => (Link: partner, Portrait: family.HasLivingPartner ? null : site.FindPortrait(partner)))
            .ToList();
        var classes = string.Join(" ", new[]
        {
            "couple",
            partners.Count == 1 ? "one-partner" : null,
            partners.All(partner => partner.Portrait is null) ? "no-photos" : null,
            partners.Any(partner => partner.Portrait?.Width < PersonPage.FewestPixelsToFill) ? "small-photos" : null,
            // Both take two lines if either must, so that the two sides stay level.
            partners.Any(partner => partner.Link.Dates?.Length > LongestDatesOnOneLine) ? "long-dates" : null,
        }.Where(name => name is not null));
        var sides = partners.Select(partner => RenderPartner(partner.Link, partner.Portrait, site)).ToList();
        return Html.Of($"""
            <div class="opening family-opening">
            <h1 class="for-screen-readers">{family.Page.Title}</h1>
            <div class="{classes}">
            {sides[0]}
            {(sides.Count == 1 ? Html.Empty : Html.Of($"{RenderMarriage(family.Marriage)}{Html.Join(sides.Skip(1))}"))}
            </div>
            </div>
            """);
    }

    /// <summary>Given names are small and the surname large, so that a long name and a short one have the same shape.</summary>
    private static Html RenderPartner(PersonLink partner, PublishedPortrait? portrait, PublishedSite site)
    {
        var (givenNames, surname, letters) = SplitName(partner.Name, site.People.FirstOrDefault(other => other.Link.GrampsId == partner.GrampsId)?.Surname);
        var isLong = surname.Split(' ', '-').Max(word => word.Length) > LongestLargeWord;
        return Html.Of($"""
            <a class="partner" href="{PageParts.PathToRoot}{partner.Page.Path}">
            {Html.IfAny(portrait, photo => Html.Of($"""<span class="partner-photo"><img src="{PageParts.PortraitPath(photo)}" width="{photo.Width}" height="{photo.Height}" alt=""></span>"""))}
            <span class="partner-words"><span class="given-names">{givenNames}</span> <span class="surname{(isLong ? " long-surname" : "")}">{surname}{(letters.Length == 0 ? Html.Empty : Html.Of($""" <span class="letters">{letters}</span>"""))}</span> {Html.IfAny(partner.Dates, dates => Html.Of($"""<span class="partner-dates">{RenderDates(dates)}</span>"""))}</span>
            </a>

            """);
    }

    /// <summary>
    /// Letters after the surname, such as "PhD", are kept apart from it. The whole name counts as the surname if the
    /// one recorded is not in it.
    /// </summary>
    public static (string GivenNames, string Surname, string Letters) SplitName(string name, string? surname)
    {
        var start = string.IsNullOrEmpty(surname) ? -1 : $"{name} ".LastIndexOf($" {surname} ", StringComparison.Ordinal);
        return start < 0 ? ("", name, "") : (name[..start], surname!, name[(start + 1 + surname!.Length)..].Trim());
    }

    /// <summary>Dates that need two lines break between the birth and the death.</summary>
    private static Html RenderDates(string dates)
    {
        var isWorded = dates.StartsWith("Born ", StringComparison.Ordinal);
        var breakAt = isWorded ? dates.IndexOf(", died ", StringComparison.Ordinal) + 1 : dates.IndexOf("– ", StringComparison.Ordinal) + 1;
        return breakAt <= 0
            ? Html.Of($"{dates}")
            : Html.Of($"""<span class="unbroken">{dates[..breakAt]}</span> <span class="unbroken">{dates[(breakAt + 1)..]}</span>""");
    }

    private static Html RenderMarriage(PublishedMarriage? marriage)
    {
        if (marriage is null)
        {
            return Html.Of($"""<p class="marriage"><span class="marriage-when"><span>and</span></span></p>""");
        }

        // On larger screens the year stands alone beneath "Married", which then needs no "in".
        const string About = "about ";
        var isAbout = marriage.Year?.StartsWith(About, StringComparison.Ordinal) == true;
        var year = isAbout ? marriage.Year![About.Length..] : marriage.Year;
        return Html.Of($"""
            <p class="marriage"><span class="marriage-when"><span>Married{(year is null ? Html.Empty : Html.Of($"""<span class="marriage-in"> in</span>{(isAbout ? " about" : "")}"""))}</span>{Html.IfAny(year, text => Html.Of($""" <span class="marriage-year">{text}</span>"""))}</span>{Html.IfAny(marriage.Town, town => Html.Of($""" <span class="marriage-place">{Html.Join(town.Split(", ").Select(RenderPlacePart), " ")}</span>"""))}</p>

            """);

        Html RenderPlacePart(string part, int index) =>
            Html.Of($"""<span class="unbroken">{part}{(index < marriage.Town!.Split(", ").Length - 1 ? "," : "")}</span>""");
    }

    /// <summary>
    /// If any child has a photo or is treated as living, everyone without a photo has their initial. The names then
    /// line up, and no brother or sister is singled out as living.
    /// </summary>
    private static Html RenderChildren(PublishedFamily family, PublishedSite site)
    {
        if (family.Children.Count == 0)
        {
            return Html.Empty;
        }

        var children = family.Children.Select(child => (Link: child, Portrait: site.FindPortrait(child))).ToList();
        var livingIds = site.People.Where(person => person.IsTreatedAsLiving).Select(person => person.Link.GrampsId).ToHashSet();
        var hasFaces = children.Any(child => child.Portrait is not null || livingIds.Contains(child.Link.GrampsId));
        return Html.Of($"""
            <section class="children" id="children">
            <h2>{DescribeChildren(family)}</h2>
            <ul>
            {Html.Each(children, child => Html.Of($"""
            <li><a href="{PageParts.PathToRoot}{child.Link.Page.Path}">{(hasFaces ? RenderFace(child.Link, child.Portrait) : Html.Empty)}<span><span class="child-name">{child.Link.Name}</span>{PageParts.RenderHiddenLineName(child.Link, family.Line)}{RenderDetail(child.Link.Dates, RenderDates)}{RenderDetail(child.Link.Relationship, text => Html.Of($"{text}"))}</span></a></li>

            """))}
            </ul>
            </section>
            """);

        static Html RenderDetail(string? detail, Func<string, Html> render) =>
            Html.IfAny(detail, text => Html.Of($""" <span class="child-detail">{render(text)}</span>"""));
    }

    private static Html RenderFace(PersonLink child, PublishedPortrait? portrait) => portrait is null
        ? Html.Of($"""<span class="face initial" aria-hidden="true">{StringInfo.GetNextTextElement(child.Name)}</span>""")
        : Html.Of($"""<img class="face" src="{PageParts.PortraitPath(portrait)}" width="{portrait.Width}" height="{portrait.Height}" loading="lazy" alt="">""");

    /// <summary>"Their" would be wrong for a stepchild or foster child.</summary>
    private static string DescribeChildren(PublishedFamily family)
    {
        var count = family.Children.Count;
        return family.Children.Any(child => child.Relationship is not null) ? $"{(count == 1 ? "Child" : "Children")} in this family"
            : family.Partners.Count == 1 ? count == 1 ? "Child" : $"{count} children"
            : count == 1 ? "Their child" : $"Their {count} children";
    }
}
