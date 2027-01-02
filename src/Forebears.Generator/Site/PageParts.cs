using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <param name="Id">The section's address on the page, used by its tab.</param>
public sealed record PageSection(string Id, string Heading, string TabName, Html Content);

/// <summary>The parts that person, family, place and source pages share.</summary>
public static class PageParts
{
    /// <summary>The way from any page except the home page to the top of the site.</summary>
    public const string PathToRoot = "../";

    private const int MostLargePhotos = 12;

    /// <summary>
    /// Puts sections on the page, leaving out any that are empty. The first usually comes straight after the
    /// introduction, before the tabs, so that phones show it without a tap.
    /// </summary>
    /// <param name="branches">Null if the page belongs to no branch, so it never says it is outside the reader's side.</param>
    /// <param name="strip">Something about the page itself, set along its top edge, apart from the content.</param>
    /// <param name="startsWithTabs">Puts the tabs straight after an introduction that says enough by itself.</param>
    /// <param name="hasTabs">False for pages too short to need a way to jump between sections.</param>
    /// <param name="asksForPhoto">Invites readers to send a photo of the person the page is about.</param>
    /// <param name="abovePage">A way back, set on the desk above the page itself.</param>
    /// <param name="ending">What to read next, after the last section.</param>
    public static Html RenderPage(PublishedSite site, PageLink page, string grampsId, FamilyLine? line, Html introduction, IEnumerable<PageSection> sections, BranchNumbers? branches = null, Html? strip = null, bool startsWithTabs = false, bool hasTabs = true, bool asksForPhoto = false, Html? abovePage = null, Html? ending = null)
    {
        var filledSections = sections.Where(section => !section.Content.IsEmpty).ToList();
        var leadingCount = startsWithTabs ? 0 : 1;
        var content = Html.Of($"""
            <main class="book" id="content">
            {(abovePage is null ? Html.Empty : Html.Of($"""<div class="above-page">{abovePage}</div>"""))}
            <div class="page page-start">
            {strip ?? Html.Empty}
            {RenderOutsideNotes(site, line, branches)}
            {introduction}
            {Html.Each(filledSections.Take(leadingCount), RenderSection)}
            </div>
            {(hasTabs ? RenderTabs(filledSections, startsWithTabs) : Html.Empty)}
            <div class="page page-end">
            {Html.Each(filledSections.Skip(leadingCount), RenderSection)}
            {ending ?? Html.Empty}
            {(filledSections.Count < 2 ? Html.Empty : Html.Of($"""<p class="back-to-top"><a href="#content">Back to top</a></p>"""))}
            {RenderCorrection(site, $"{page.Title} ({grampsId})", asksForPhoto)}
            </div>
            </main>
            """);
        return PageLayout.Render(site, page.Title, line, PathToRoot, content);
    }

    /// <summary>
    /// Leads on to a relative, in the colour of their own line. They have always died, so their photo may be shown even on
    /// the page of someone living.
    /// </summary>
    public static Html RenderNextPerson(NextPerson next, PublishedSite site) => Html.Of($"""
        <a class="next-person {PageLayout.LineClass(next.Person.Line)}" href="{PathToRoot}{next.Person.Page.Path}">
        {Html.IfAny(site.FindPortrait(next.Person), portrait => RenderFace(portrait))}
        <span><span class="next-label">Next, meet</span> <span class="next-name">{next.Person.Name}</span><span class="for-screen-readers">, </span> <span class="next-connection">{next.Connection}</span></span>
        </a>

        """);

    /// <summary>A small photo beside someone's name, which already says who it is.</summary>
    public static Html RenderFace(PublishedPortrait portrait, string pathToRoot = PathToRoot) =>
        Html.Of($"""<img src="{PortraitPath(portrait, pathToRoot)}" width="{portrait.Width}" height="{portrait.Height}" loading="lazy" alt="">""");

    /// <param name="subject">What the page is about, for the subject of the email.</param>
    public static Html RenderCorrection(PublishedSite site, string subject, bool asksForPhoto = false) => Html.Of($"""
        <div class="correction">
        <p class="buttons"><a class="button" href="{CreateEmailLink($"Correction for {subject}", site)}">Suggest a correction</a>{(asksForPhoto ? Html.Of($"""<a class="button" href="{CreateEmailLink($"Photo of {subject}", site)}">Send a photo</a>""") : Html.Empty)}</p>
        <p>Or write to {site.CorrectionsEmailAddress}</p>
        </div>
        """);

    /// <summary>One note for each side the page is not part of. The styles show only the one for the reader's side.</summary>
    private static Html RenderOutsideNotes(PublishedSite site, FamilyLine? pageLine, BranchNumbers? branches) => Html.Each(
        site.Lines.Where(line => branches?.Contains(line.Number) == false),
        line => Html.Of($"""
            <p class="outside-note for-side" data-for="{line.Number}">This page is from {(pageLine is null ? "another part of the family" : $"the {pageLine.Name}")}. The site is showing the {line.Name}.</p>

            """));

    /// <summary>The line of the person or family, above their name. It opens the line's home page, which becomes the reader's side.</summary>
    public static Html RenderPageLine(FamilyLine line) => Html.Of($"""
        <p class="page-line"><a class="line-label {PageLayout.LineClass(line)}" href="{PageLayout.SideLink(line, PathToRoot)}">{line.Name}</a></p>
        """);

    public static Html RenderLink(PageLink page) => RenderLink(page, PathToRoot);

    public static Html RenderLink(PageLink page, string pathToRoot) => Html.Of($"""<a href="{pathToRoot}{page.Path}">{page.Title}</a>""");

    /// <summary>People stand out from other links by a soft tab in the colour of their line.</summary>
    /// <param name="words">What a note calls them, or null for their name.</param>
    public static Html RenderPersonLink(PersonLink person, string pathToRoot = PathToRoot, string partOfPage = "", string? words = null) =>
        Html.Of($"""<a class="person {PageLayout.LineClass(person.Line)}" href="{pathToRoot}{person.Page.Path}{partOfPage}">{words ?? person.Name}</a>""");

    /// <summary>For lists that mix people with families and places.</summary>
    /// <param name="partOfPage">The part of the page to go to, such as "#photos", or nothing for the top.</param>
    public static Html RenderLink(PageLink page, PublishedSite site, string partOfPage = "") =>
        site.People.FirstOrDefault(person => person.Link.Page.Path == page.Path) is { } person
            ? RenderPersonLink(person.Link, partOfPage: partOfPage)
            : RenderLink(page with { Path = page.Path + partOfPage });

    public static Html RenderLinks(IEnumerable<PageLink> pages) => Html.Join(pages.Select(RenderLink), ", ");

    /// <summary>
    /// A row of people. Screen readers hear the line of anyone whose line differs from the page's, because they
    /// cannot see its colour.
    /// </summary>
    public static Html RenderPeople(string heading, IReadOnlyList<PersonLink> people, FamilyLine? pageLine, string? explanation = null) => people.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <div class="row">
            <div class="row-heading">
            <h3>{heading}</h3>
            {Html.IfAny(explanation, text => Html.Of($"<p>{text}</p>"))}
            </div>
            <ul class="relatives">
            {Html.Each(people, person => Html.Of($"""
            <li>{RenderPersonLink(person)}{RenderHiddenLineName(person, pageLine)}{RenderPersonDetails(person, namesLine: false)}</li>

            """))}
            </ul>
            </div>

            """);

    public static Html RenderHiddenLineName(PersonLink person, FamilyLine? pageLine) =>
        Html.IfAny(person.Line == pageLine ? null : person.Line, line => Html.Of($"""<span class="for-screen-readers">, {line.Name}</span>"""));

    private const int NamesShownAtFirst = 4;

    /// <summary>The people at an event. A link at the end of the first few names opens the rest in place.</summary>
    /// <param name="eventTitle">Tells screen readers which event the link is for.</param>
    public static Html RenderNames(IReadOnlyList<PersonLink> people, string eventTitle)
    {
        // "+ 1 more" would take as much room as the name it hides.
        var shownAtFirst = people.Count == NamesShownAtFirst + 1 ? people.Count : NamesShownAtFirst;
        return Html.Of($"""
            <ul class="names">
            {Html.Each(people.Take(shownAtFirst), RenderName)}
            {(people.Count <= shownAtFirst ? Html.Empty : Html.Of($"""
            <li class="more-people">
            <details>
            <summary>+ {people.Count - shownAtFirst} more<span class="for-screen-readers"> people for {eventTitle}</span></summary>
            <ul>
            {Html.Each(people.Skip(shownAtFirst), RenderName)}
            </ul>
            </details>
            </li>
            """))}
            </ul>
            """);

        static Html RenderName(PersonLink person) => Html.Of($"<li>{RenderPersonLink(person)}</li>");
    }

    /// <summary>
    /// A few photos are shown large, with their captions. More than that become rows of small photos, and their
    /// captions are left to each photo's own page.
    /// </summary>
    public static Html RenderPhotos(IReadOnlyList<PublishedImage> photos, PageLink page)
    {
        if (photos.Count == 0)
        {
            return Html.Empty;
        }

        if (photos.Count <= MostLargePhotos)
        {
            return Html.Of($"""
                <div class="photos">
                {Html.Each(photos, photo => RenderFigure(photo, SmallImagePath(photo), $"See larger photo: {photo.Caption ?? $"Photo from the page of {page.Title}"}", photo.Caption, album: page))}
                </div>
                """);
        }

        var smallPhotos = photos
            .Select((photo, index) => RenderFigure(photo, ThumbnailPath(photo), $"See larger photo: {photo.Caption ?? $"Photo {index + 1} of {photos.Count} from the page of {page.Title}"}", caption: null, album: page))
            .ToList();
        return Html.Of($"""
            <div class="photos photo-rows">
            {Html.Join(smallPhotos.Take(MostLargePhotos))}
            <details class="all-photos">
            <summary class="button"><span class="when-closed">Show all {photos.Count} photos</span><span class="when-open">Show fewer photos</span></summary>
            {Html.Join(smallPhotos.Skip(MostLargePhotos))}
            </details>
            </div>
            """);
    }

    /// <summary>Photos chosen from other pages, each with its title so that it makes sense on its own.</summary>
    public static Html RenderPhotoSelection(IEnumerable<PublishedImagePage> photos, string pathToRoot) => Html.Of($"""
        <div class="photos">
        {Html.Each(photos, photo => RenderFigure(photo.Image, SmallImagePath(photo.Image, pathToRoot), $"See larger photo: {photo.Title}", photo.Title, pathToRoot))}
        </div>
        """);

    /// <summary>
    /// The first scan, small, to show that there is something to look at. A single scan opens by itself, and more are
    /// all on the source's page.
    /// </summary>
    public static Html RenderScanPreview(PublishedDocument document) => document.Scans.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <p class="scan-preview"><a href="{PathToRoot}{(document.Scans.Count == 1 ? document.Scans[0].PagePath : $"{document.Source.Path}#scans")}"><img src="{ThumbnailPath(document.Scans[0])}" width="{document.Scans[0].Width}" height="{document.Scans[0].Height}" style="--shape: {FormatShape(document.Scans[0])}" loading="lazy" alt=""><span>{(document.Scans.Count == 1 ? "See the citation" : "See the citations")}<span class="for-screen-readers"> of {document.Source.Title}</span></span></a></p>
            """);

    /// <summary>For the source's own page, where the scans come first.</summary>
    public static Html RenderLargerScans(IReadOnlyList<PublishedImage> scans, string sourceTitle) => scans.Count == 0
        ? Html.Empty
        : Html.Of($"""<div class="scans">{Html.Each(scans, scan => RenderFigure(scan, SmallImagePath(scan), $"See larger scan: {scan.Caption ?? $"Scan from {sourceTitle}"}", scan.Caption))}</div>""");

    /// <param name="page">A person's page, so that their name in their own notes does not link back to it.</param>
    public static Html RenderNotes(IReadOnlyList<PublishedNote> notes, PageLink? page = null) =>
        Html.Each(notes, note => Html.Of($"""<div class="note">{NoteText.Render(note, page)}</div>"""));

    public static Html RenderDocuments(IReadOnlyList<PublishedDocument> documents) => Html.Each(documents, document => Html.Of($"""
        <article class="document">
        <h3>{RenderLink(document.Source)}</h3>
        {Html.IfAny(document.Author, author => Html.Of($"<p>By {ExternalLinks.Render(author)}</p>"))}
        {Html.IfAny(document.PublicationDetails, details => Html.Of($"<p>{ExternalLinks.Render(details)}</p>"))}
        {Html.Each(document.Citations, RenderCitation)}
        {RenderScanPreview(document)}
        </article>

        """));

    /// <summary>
    /// Only on the source's own page, and only if its title or a citation's title already names the person. Elsewhere it would hint that someone hidden was involved.
    /// </summary>
    public static Html RenderSourceWarning(bool namesHiddenPerson) => namesHiddenPerson
        ? Html.Of($"""<p class="source-warning">Names someone living or private, so some details may be left out.</p>""")
        : Html.Empty;

    public static string DescribeCitation(PublishedCitation citation) =>
        string.Join(", ", new[] { citation.Title, citation.Date }.Where(detail => detail is not null));

    public static Html RenderCitation(PublishedCitation citation)
    {
        var details = DescribeCitation(citation);
        return Html.Of($"""{(details.Length == 0 ? Html.Empty : Html.Of($"<p>{ExternalLinks.Render(details)}</p>"))}{RenderNotes(citation.Notes)}""");
    }

    public static string FullImagePath(PublishedImage image) => $"{PathToRoot}media/{image.FileName}";

    public static string SmallImagePath(PublishedImage image, string pathToRoot = PathToRoot) => $"{pathToRoot}media/{image.SmallFileName}";

    public static string PortraitPath(PublishedPortrait portrait, string pathToRoot = PathToRoot) => $"{pathToRoot}media/{portrait.FileName}";

    private static string ThumbnailPath(PublishedImage image) => $"{PathToRoot}media/{image.ThumbnailFileName}";

    /// <summary>The page for an image, which then steps through the photos of the page the reader came from.</summary>
    public static string ImagePagePath(PublishedImage image, PageLink album) => $"{PathToRoot}{image.PagePath}?from={album.Path}";

    private static Html RenderSection(PageSection section) => Html.Of($"""
        <section id="{section.Id}">
        <h2>{section.Heading}</h2>
        {section.Content}
        </section>

        """);

    /// <summary>With only one section there is nothing to jump to, so there are no tabs.</summary>
    private static Html RenderTabs(List<PageSection> sections, bool listsFirst) => sections.Count < 2
        ? Html.Empty
        : Html.Of($"""
            <nav class="tabs{(listsFirst ? " all-tabs" : "")}" aria-label="Sections of this page">
            <p class="tabs-heading">Jump to</p>
            <ul>
            {Html.Each(sections, section => Html.Of($"""<li><a href="#{section.Id}">{section.TabName}</a></li>"""))}
            </ul>
            </nav>
            """);

    public static Html RenderPersonDetails(PersonLink person, bool namesLine)
    {
        var details = new[]
        {
            Html.IfAny(person.Dates, dates => Html.Of($"<span>{dates.InFull}</span>")),
            Html.IfAny(person.Relationship?.Words, relationship => Html.Of($"<span>{relationship}</span>")),
            Html.IfAny(namesLine ? person.Line : null, PageLayout.LineLabel),
        }.Where(detail => !detail.IsEmpty).ToList();
        return details.Count == 0 ? Html.Empty : Html.Of($"""<div class="relative-details">{Html.Join(details, " ")}</div>""");
    }

    /// <summary>The image's shape is given to the styles, so the page keeps space for it before it loads.</summary>
    /// <param name="album">The page whose Photos section this is in, or null for any other image.</param>
    private static Html RenderFigure(PublishedImage image, string filePath, string description, string? caption, string pathToRoot = PathToRoot, PageLink? album = null) => Html.Of($"""
        <figure{(album is null ? Html.Empty : Html.Of($" id=\"{image.PhotoId}\""))} style="{DescribeShape(image)}">
        <a href="{(album is null ? $"{pathToRoot}{image.PagePath}" : ImagePagePath(image, album))}"><img src="{filePath}" width="{image.Width}" height="{image.Height}" loading="lazy" alt="{description}"></a>
        {Html.IfAny(caption, text => Html.Of($"<figcaption>{text}</figcaption>"))}
        </figure>

        """);

    public static string DescribeShape(PublishedImage image) => $"--shape: {FormatShape(image)}; --full-width: {image.Width}px";

    /// <summary>The width as a share of the height.</summary>
    public static string FormatShape(PublishedImage image) => ((double)image.Width / image.Height).ToString("0.####", CultureInfo.InvariantCulture);

    private static string CreateEmailLink(string emailSubject, PublishedSite site)
    {
        var subject = Uri.EscapeDataString(emailSubject);
        return $"mailto:{Uri.EscapeDataString(site.CorrectionsEmailAddress).Replace("%40", "@")}?subject={subject}";
    }
}
