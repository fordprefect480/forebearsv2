using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class PersonPage
{
    public static Html Render(PublishedPerson person, PublishedSite site) => PageParts.RenderPage(
        site,
        person.Link.Page,
        person.Link.GrampsId,
        person.Link.Line,
        RenderIntroduction(person),
        [
            new PageSection("family", "Close family", "Family", RenderFamily(person)),
            new PageSection("life", "Life", "Life", PageParts.RenderTimeline(person.Events)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(person.Photos, person.Link.Name)),
            new PageSection("notes", "Notes", "Notes", RenderNotes(person)),
            new PageSection("documents", "Documents", "Documents", PageParts.RenderDocuments(person.Documents)),
        ]);

    private static Html RenderIntroduction(PublishedPerson person) => Html.Of($"""
        <div class="introduction">
        <h1>{person.Link.Name}</h1>
        <div class="introduction-details">
        {Html.IfAny(person.Link.Dates, dates => Html.Of($"""<p class="life-dates">{dates}</p>"""))}
        {Html.IfAny(person.Link.Line, line => Html.Of($"<p>{PageLayout.LineLabel(line)}</p>"))}
        </div>
        {Html.IfAny(person.Portrait, portrait => Html.Of($"""<img class="portrait" src="{PageParts.SmallImagePath(portrait)}" width="{portrait.Width}" height="{portrait.Height}" alt="{person.Link.Name}">"""))}
        </div>
        """);

    private static Html RenderFamily(PublishedPerson person)
    {
        var pageLine = person.Link.Line;
        var groups = new List<Html>();
        if (person.Parents.Count > 0)
        {
            var heading = person.Parents.Count == 1 ? "Parent" : "Parents";
            groups.Add(RenderGroup(PageParts.RenderPeople(heading, person.Parents, pageLine), person.ParentFamilies));
        }

        groups.AddRange(person.Couples.Select(couple => RenderCouple(couple, person.Couples.Count > 1, pageLine)));
        groups.Add(PageParts.RenderPeople("Brothers and sisters", person.Siblings, pageLine));
        groups.AddRange(person.HalfSiblings.Select(group =>
            PageParts.RenderPeople("Half-brothers and half-sisters", group.People, pageLine, $"Children of {group.Parents}")));
        var content = Html.Join(groups);
        return content.IsEmpty ? Html.Of($"<p>No close family is recorded.</p>") : content;
    }

    /// <summary>Keeps a partner and the children of that couple together, so each family reads as one group.</summary>
    private static Html RenderCouple(PublishedCouple couple, bool hasSeveralCouples, FamilyLine? pageLine)
    {
        var childWord = couple.Children.Count == 1 ? "child" : "children";
        var isBlendedFamily = couple.Children.Any(child => child.Relationship is "stepchild" or "foster child");
        var childrenHeading = isBlendedFamily ? "Children in this family"
            : couple.Partner is not null ? $"Their {childWord}"
            : hasSeveralCouples ? $"Other {childWord}"
            : couple.Children.Count == 1 ? "Child" : "Children";
        return RenderGroup(
            Html.Of($"""
                {PageParts.RenderPeople("Partner", couple.Partner is null ? [] : [couple.Partner], pageLine)}
                {PageParts.RenderPeople(childrenHeading, couple.Children, pageLine)}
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
        <p class="family-link"><a href="../{page.Path}" aria-label="More about this family: {page.Title}">More about this family</a></p>

        """))}
        </div>

        """);
}
