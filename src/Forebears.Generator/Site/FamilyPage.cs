using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class FamilyPage
{
    public static Html Render(PublishedFamily family, PublishedSite site) => PageParts.RenderPage(
        site,
        family.Page,
        family.GrampsId,
        family.Line,
        Html.Of($"""
            <div class="introduction introduction-plain">
            {Html.IfAny(family.Line, line => Html.Of($"""<p class="page-line">{PageLayout.LineLabel(line)}</p>"""))}
            <h1>{family.Page.Title}</h1>
            </div>
            """),
        [
            new PageSection("family", "Family", "Family", RenderMembers(family)),
            new PageSection("timeline", "Timeline", "Timeline", PageParts.RenderTimeline(family.Events)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(family.Photos, family.Page.Title)),
            new PageSection("notes", "Notes", "Notes", PageParts.RenderNotes(family.Notes)),
            new PageSection("evidence", "Evidence", "Evidence", PageParts.RenderDocuments(family.Documents)),
        ],
        family.Branches);

    private static Html RenderMembers(PublishedFamily family) => Html.Of($"""
        <div class="family-group">
        {PageParts.RenderPeople(family.Partners.Count == 1 ? "Parent" : "Couple", family.Partners, family.Line)}
        {PageParts.RenderPeople(family.Children.Count == 1 ? "Child" : "Children", family.Children, family.Line)}
        </div>
        """);
}
