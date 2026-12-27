using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class PersonPage
{
    /// <summary>States the general rule, not that this person is living, because anyone whose status is unsure is treated as living.</summary>
    private static readonly Html PrivacyLabel = Html.Of($"""<p class="privacy-label">Details of living people are kept private</p>""");

    public static Html Render(PublishedPerson person, PublishedSite site) => PageParts.RenderPage(
        site,
        person.Link.Page,
        person.Link.GrampsId,
        person.Link.Line,
        RenderIntroduction(person),
        [
            new PageSection("family", "Close family", "Family", RenderFamily(person, person.Link.Line)),
            new PageSection("timeline", "Timeline", "Timeline", PageParts.RenderTimeline(person.Events)),
            new PageSection("notes", "Notes", "Notes", RenderNotes(person)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(person.Photos, person.Link.Page)),
            new PageSection("evidence", "Evidence", "Evidence", PageParts.RenderDocuments(person.Documents)),
        ],
        person.Link.Branches);

    private static Html RenderIntroduction(PublishedPerson person) => Html.Of($"""
        <div class="introduction">
        <div class="page-line">
        {Html.IfAny(person.Link.Line, line => Html.Of($"<p>{PageLayout.LineLabel(line)}</p>"))}
        {(person.IsTreatedAsLiving ? PrivacyLabel : Html.Empty)}
        </div>
        <h1>{person.Link.Name}</h1>
        <div class="introduction-details">
        {Html.IfAny(person.Link.Dates, dates => Html.Of($"""<p class="life-dates">{dates}</p>"""))}
        </div>
        {Html.IfAny(person.Portrait, portrait => Html.Of($"""<img class="portrait" src="{PageParts.SmallImagePath(portrait)}" width="{portrait.Width}" height="{portrait.Height}" alt="{person.Link.Name}">"""))}
        </div>
        """);

    /// <summary>A person's parents, partners and children, for the home page. Links there start from the top of the site.</summary>
    public static Html RenderFamilySummary(PublishedPerson person, FamilyLine pageLine) => Html.Of($"""
        {RenderParents(person, pageLine, "")}
        {Html.Each(person.Couples, couple => RenderCouple(couple with { FamilyPage = null }, person.Couples.Count > 1, pageLine, ""))}
        """);

    private static Html RenderFamily(PublishedPerson person, FamilyLine? pageLine)
    {
        var groups = new List<Html>();
        if (person.Parents.Count > 0)
        {
            groups.Add(RenderGroup(RenderParents(person, pageLine), person.ParentFamilies));
        }

        groups.AddRange(person.Couples.Select(couple => RenderCouple(couple, person.Couples.Count > 1, pageLine)));
        groups.Add(PageParts.RenderPeople("Brothers and sisters", person.Siblings, pageLine));
        groups.AddRange(person.HalfSiblings.Select(group =>
            PageParts.RenderPeople("Half-brothers and half-sisters", group.People, pageLine, $"Children of {group.Parents}")));
        var content = Html.Join(groups);
        return content.IsEmpty ? Html.Of($"<p>No close family is recorded.</p>") : content;
    }

    private static Html RenderParents(PublishedPerson person, FamilyLine? pageLine, string pathToRoot = PageParts.PathToRoot) =>
        PageParts.RenderPeople(person.Parents.Count == 1 ? "Parent" : "Parents", person.Parents, pageLine, pathToRoot: pathToRoot);

    /// <summary>Keeps a partner and the children of that couple together, so each family reads as one group.</summary>
    private static Html RenderCouple(PublishedCouple couple, bool hasSeveralCouples, FamilyLine? pageLine, string pathToRoot = PageParts.PathToRoot)
    {
        var childWord = couple.Children.Count == 1 ? "child" : "children";
        var isBlendedFamily = couple.Children.Any(child => child.Relationship is "stepchild" or "foster child");
        var childrenHeading = isBlendedFamily ? "Children in this family"
            : couple.Partner is not null ? $"Their {childWord}"
            : hasSeveralCouples ? $"Other {childWord}"
            : couple.Children.Count == 1 ? "Child" : "Children";
        return RenderGroup(
            Html.Of($"""
                {PageParts.RenderPeople("Partner", couple.Partner is null ? [] : [couple.Partner], pageLine, pathToRoot: pathToRoot)}
                {PageParts.RenderPeople(childrenHeading, couple.Children, pageLine, pathToRoot: pathToRoot)}
                """),
            couple.FamilyPage is null ? [] : [couple.FamilyPage]);
    }

    private static Html RenderNotes(PublishedPerson person) => Html.Of($"""
        {PageParts.RenderNotes(person.Notes)}
        {Html.Each(person.NotesAboutFamilies, family => Html.Of($"""
        <h3 class="notes-heading">About {family.Family}</h3>
        {PageParts.RenderNotes(family.Notes)}

        """))}
        """);

    private static Html RenderGroup(Html rows, IReadOnlyList<PageLink> familyPages) => Html.Of($"""
        <div class="family-group">
        {rows}
        {Html.Each(familyPages, page => Html.Of($"""
        <p class="family-link"><a href="{PageParts.PathToRoot}{page.Path}" aria-label="More about this family: {page.Title}">More about this family</a></p>

        """))}
        </div>

        """);
}
