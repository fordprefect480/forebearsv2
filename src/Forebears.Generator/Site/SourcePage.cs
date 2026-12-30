using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class SourcePage
{
    public static Html Render(PublishedSource source, PublishedSite site) => PageParts.RenderPage(
        site,
        source.Page,
        source.GrampsId,
        line: null,
        Html.Of($"""
            <div class="introduction introduction-plain">
            <h1>{source.Page.Title}</h1>
            {Html.IfAny(source.Author, author => Html.Of($"<p>By {ExternalLinks.Render(author)}</p>"))}
            {Html.IfAny(source.PublicationDetails, details => Html.Of($"<p>{ExternalLinks.Render(details)}</p>"))}
            {PageParts.RenderSourceWarning(source.NamesHiddenPerson)}
            </div>
            """),
        [
            new PageSection("scans", "Scans", "Scans", PageParts.RenderLargerScans(source.Scans, source.Page.Title)),
            new PageSection("notes", "Notes", "Notes", PageParts.RenderNotes(source.Notes)),
            new PageSection("mentions", "Who and what it mentions", "Mentions", Html.Each(source.Mentions, mention => RenderMention(mention, site, source.NamesHiddenPerson))),
        ]);

    private static Html RenderMention(PublishedMention mention, PublishedSite site, bool hasWarning) => Html.Of($"""
        <article class="document">
        {Html.IfAny(mention.Citation, citation => RenderCitation(citation, hasWarning))}
        <ul class="relatives">
        {Html.Each(mention.Pages, page => Html.Of($"<li>{PageParts.RenderLink(page, site)}</li>"))}
        </ul>
        </article>

        """);

    private static Html RenderCitation(PublishedCitation citation, bool hasWarning)
    {
        var details = PageParts.DescribeCitation(citation);
        return Html.Of($"""{(details.Length == 0 ? Html.Empty : Html.Of($"<h3>{ExternalLinks.Render(details)}</h3>"))}{PageParts.RenderSourceWarning(citation.NamesHiddenPerson && !hasWarning)}{PageParts.RenderNotes(citation.Notes)}""");
    }
}
