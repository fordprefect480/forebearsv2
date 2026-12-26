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
            <h1>{family.Page.Title}</h1>
            {Html.IfAny(family.Line, line => Html.Of($"<p>{PageLayout.LineLabel(line)}</p>"))}
            </div>
            """),
        [
            new PageSection("family", "Family", "Family", RenderMembers(family)),
            new PageSection("life", "Life together", "Life", PageParts.RenderTimeline(family.Events)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(family.Photos, family.Page.Title)),
            new PageSection("notes", "Notes", "Notes", PageParts.RenderNotes(family.Notes)),
            new PageSection("documents", "Documents", "Documents", PageParts.RenderDocuments(family.Documents)),
        ]);

    private static Html RenderMembers(PublishedFamily family) => Html.Of($"""
        <div class="family-group">
        {PageParts.RenderPeople(family.Partners.Count == 1 ? "Parent" : "Couple", family.Partners, family.Line)}
        {PageParts.RenderPeople(family.Children.Count == 1 ? "Child" : "Children", family.Children, family.Line)}
        </div>
        """);
}
