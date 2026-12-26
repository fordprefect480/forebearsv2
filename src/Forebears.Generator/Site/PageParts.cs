using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <param name="Id">The section's address on the page, used by its tab.</param>
public sealed record PageSection(string Id, string Heading, string TabName, Html Content);

/// <summary>The parts that person, family, place and source pages share.</summary>
public static class PageParts
{
    private const string PathToRoot = "../";

    /// <summary>
    /// Puts sections on the page, leaving out any that are empty. The first comes straight after the introduction,
    /// before the tabs, so that phones show it without a tap.
    /// </summary>
    public static Html RenderPage(PublishedSite site, PageLink page, string grampsId, FamilyLine? line, Html introduction, IEnumerable<PageSection> sections)
    {
        var filledSections = sections.Where(section => !section.Content.IsEmpty).ToList();
        var content = Html.Of($"""
            <main class="book" id="content">
            <div class="page page-start">
            {introduction}
            {Html.Each(filledSections.Take(1), RenderSection)}
            </div>
            {RenderTabs(filledSections)}
            <div class="page page-end">
            {Html.Each(filledSections.Skip(1), RenderSection)}
            {(filledSections.Count < 2 ? Html.Empty : Html.Of($"""<p class="back-to-top"><a href="#content">Back to top</a></p>"""))}
            <div class="correction">
            <p><a class="button" href="{CreateCorrectionLink(page, grampsId, site)}">Suggest a correction</a></p>
            <p>Or write to {site.CorrectionsEmailAddress}</p>
            </div>
            </div>
            </main>
            """);
        return PageLayout.Render(site, page.Title, line, PathToRoot, content);
    }

    public static Html RenderLink(PageLink page) => Html.Of($"""<a href="{PathToRoot}{page.Path}">{page.Title}</a>""");

    public static Html RenderLinks(IEnumerable<PageLink> pages) => Html.Join(pages.Select(RenderLink), ", ");

    /// <summary>A row of people. The line is named only for those whose line differs from the page's.</summary>
    public static Html RenderPeople(string heading, IReadOnlyList<PersonLink> people, FamilyLine? pageLine, string? explanation = null) => people.Count == 0
        ? Html.Empty
        : RenderRow(heading, people.Select(person => Html.Of($"{RenderLink(person.Page)}{RenderPersonDetails(person, pageLine)}")), explanation);

    public static Html RenderRow(string heading, IEnumerable<Html> items, string? explanation = null) => Html.Of($"""
        <div class="row">
        <div class="row-heading">
        <h3>{heading}</h3>
        {Html.IfAny(explanation, text => Html.Of($"<p>{text}</p>"))}
        </div>
        <ul class="relatives">
        {Html.Each(items, item => Html.Of($"""
        <li>{item}</li>

        """))}
        </ul>
        </div>

        """);

    /// <summary>
    /// Draws a line from the first event to the last, or to the person's death. Later events, such as a burial,
    /// come after the end of the line. Events without a clear year are listed below it.
    /// </summary>
    public static Html RenderTimeline(IReadOnlyList<PublishedEvent> events)
    {
        var dated = events.Where(lifeEvent => lifeEvent.Year is not null).ToList();
        var undated = events.Where(lifeEvent => lifeEvent.Year is null).ToList();
        var bars = TimelineBars.Arrange(dated.TakeWhile(lifeEvent => !lifeEvent.IsAfterDeath).ToList());
        var laneCount = bars.SelectMany(pieces => pieces).Select(piece => piece.Lane).DefaultIfEmpty(0).Max();
        var endOfLine = dated.LastOrDefault(lifeEvent => !lifeEvent.IsAfterDeath);
        return Html.Of($"""
            {(dated.Count == 0 ? Html.Empty : Html.Of($"""
            <ol class="timeline" style="--lanes: {laneCount}">
            {Html.Each(dated.Select((lifeEvent, row) => RenderDatedEvent(lifeEvent, row < bars.Count ? bars[row] : [], row > 0 ? dated[row - 1] : null)), item => item)}
            </ol>
            """))}
            {(undated.Count == 0 ? Html.Empty : Html.Of($"""
            <h3 class="undated-heading">Without a clear year</h3>
            <ul class="undated">
            {Html.Each(undated, lifeEvent => Html.Of($"""
            <li>
            <h4 class="event-title">{RenderEventTitle(lifeEvent)}</h4>
            {Html.IfAny(lifeEvent.Date, date => Html.Of($"<p>{date}</p>"))}
            {RenderEventDetails(lifeEvent)}
            </li>

            """))}
            </ul>
            """))}
            """);

        Html RenderDatedEvent(PublishedEvent lifeEvent, IReadOnlyList<BarPiece> pieces, PublishedEvent? previous)
        {
            var classes = string.Join(" ", new[]
            {
                lifeEvent.IsPeriod && pieces.All(piece => piece.Part != BarPart.Start) ? "period" : null,
                lifeEvent.IsAfterDeath ? "after-death" : null,
                ReferenceEquals(lifeEvent, endOfLine) ? "end-of-line" : null,
            }.Where(name => name is not null));
            var repeatsYear = previous?.Year == lifeEvent.Year;
            var repeatsAge = repeatsYear && previous?.Age == lifeEvent.Age;
            return Html.Of($"""
                <li class="{classes}">
                <div class="timeline-when">
                <p class="timeline-year{(repeatsYear ? " repeated" : "")}">{lifeEvent.Year!.Value.ToString(CultureInfo.InvariantCulture)}</p>
                {Html.IfAny(lifeEvent.Age?.ToString(CultureInfo.InvariantCulture), age => Html.Of($"""<p class="timeline-age{(repeatsAge ? " repeated" : "")}" style="--digits: {age.Length}">Age {age}</p>"""))}
                </div>
                <div class="timeline-details">
                <h3 class="event-title">{RenderEventTitle(lifeEvent)}</h3>
                {Html.IfAny(TextFormat.CapitaliseFirst(lifeEvent.DateBesidesYear), date => Html.Of($"<p>{date}</p>"))}
                {RenderEventDetails(lifeEvent)}
                </div>
                {Html.Each(pieces, RenderBarPiece)}
                </li>

                """);
        }

        static Html RenderBarPiece(BarPiece piece) => Html.Of($"""
            {(piece.Part == BarPart.Start ? Html.Of($"""<span class="bar-link" style="--lane: {piece.Lane}"></span>""") : Html.Empty)}
            <span class="bar {piece.Part switch
            {
                BarPart.Start => "bar-start",
                BarPart.End => "bar-end",
                BarPart.EndAtEvent => "bar-end-at-event",
                _ => "bar-middle",
            }}" style="--lane: {piece.Lane}"></span>
            """);
    }

    private static Html RenderEventTitle(PublishedEvent lifeEvent) =>
        Html.Of($"{lifeEvent.Title}{Html.IfAny(lifeEvent.Partner, partner => Html.Of($" {FindJoiningWord(lifeEvent.Title)} {RenderLink(partner.Page)}"))}");

    /// <summary>Titles are Gramps event types, so this gives, for example, "Marriage to Beatrice Birch".</summary>
    private static string FindJoiningWord(string eventType) => eventType switch
    {
        "Marriage" or "Engagement" => "to",
        "Divorce" or "Annulment" => "from",
        _ => "with",
    };

    private static Html RenderEventDetails(PublishedEvent lifeEvent) => Html.Of($"""
        {Html.IfAny(lifeEvent.Description, description => Html.Of($"<p>{description}</p>"))}
        {Html.IfAny(lifeEvent.Place, place => Html.Of($"""<p class="event-place">{RenderLink(place)}</p>"""))}
        {RenderNotes(lifeEvent.Notes)}
        """);

    public static Html RenderEvent(string? date, Html title, Html details) => Html.Of($"""
        <div class="row">
        <p class="event-date">{date ?? "Date not known"}</p>
        <div>
        <h3 class="event-title">{title}</h3>
        {details}
        </div>
        </div>

        """);

    public static Html RenderPhotos(IReadOnlyList<PublishedImage> photos, string pageTitle) => photos.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <div class="photos">
            {Html.Each(photos, photo => RenderFigure(photo, "photo", $"Photo from the page of {pageTitle}"))}
            </div>
            """);

    public static Html RenderScans(IReadOnlyList<PublishedImage> scans, string sourceTitle) => scans.Count == 0
        ? Html.Empty
        : Html.Of($"""<div class="scans">{Html.Each(scans, scan => RenderFigure(scan, "scan", $"Scan from {sourceTitle}"))}</div>""");

    public static Html RenderNotes(IReadOnlyList<string> notes) => Html.Each(notes, text => Html.Of($"""<div class="note">{text}</div>"""));

    public static Html RenderDocuments(IReadOnlyList<PublishedDocument> documents) => Html.Each(documents, document => Html.Of($"""
        <article class="document">
        <h3>{RenderLink(document.Source)}</h3>
        {Html.IfAny(document.Author, author => Html.Of($"<p>By {author}</p>"))}
        {Html.IfAny(document.PublicationDetails, details => Html.Of($"<p>{details}</p>"))}
        {Html.Each(document.Citations, RenderCitation)}
        {RenderScans(document.Scans, document.Source.Title)}
        </article>

        """));

    public static string DescribeCitation(PublishedCitation citation) =>
        string.Join(", ", new[] { citation.Page, citation.Date }.Where(detail => detail is not null));

    private static Html RenderCitation(PublishedCitation citation)
    {
        var details = DescribeCitation(citation);
        return Html.Of($"""{(details.Length == 0 ? Html.Empty : Html.Of($"<p>{details}</p>"))}{RenderNotes(citation.Notes)}""");
    }

    public static string FullImagePath(PublishedImage image) => $"{PathToRoot}media/{image.FileName}";

    public static string SmallImagePath(PublishedImage image) => $"{PathToRoot}media/{image.SmallFileName}";

    private static Html RenderSection(PageSection section) => Html.Of($"""
        <section id="{section.Id}">
        <h2>{section.Heading}</h2>
        {section.Content}
        </section>

        """);

    /// <summary>With only one section there is nothing to jump to, so there are no tabs.</summary>
    private static Html RenderTabs(List<PageSection> sections) => sections.Count < 2
        ? Html.Empty
        : Html.Of($"""
            <nav class="tabs" aria-label="Sections of this page">
            <p class="tabs-heading">Jump to</p>
            <ul>
            {Html.Each(sections, section => Html.Of($"""<li><a href="#{section.Id}">{section.TabName}</a></li>"""))}
            </ul>
            </nav>
            """);

    private static Html RenderPersonDetails(PersonLink person, FamilyLine? pageLine)
    {
        var details = new[]
        {
            Html.IfAny(person.Dates, dates => Html.Of($"<span>{dates}</span>")),
            Html.IfAny(person.Relationship, relationship => Html.Of($"<span>{relationship}</span>")),
            Html.IfAny(person.Line == pageLine ? null : person.Line, PageLayout.LineLabel),
        }.Where(detail => !detail.IsEmpty).ToList();
        return details.Count == 0 ? Html.Empty : Html.Of($"""<div class="relative-details">{Html.Join(details, " ")}</div>""");
    }

    /// <summary>The image's shape is given to the styles, so the page keeps space for it before it loads.</summary>
    private static Html RenderFigure(PublishedImage image, string kind, string descriptionWithoutCaption) => Html.Of($"""
        <figure style="{DescribeShape(image)}">
        <a href="{PathToRoot}{image.PagePath}" tabindex="-1" aria-hidden="true"><img src="{SmallImagePath(image)}" width="{image.Width}" height="{image.Height}" loading="lazy" alt=""></a>
        <figcaption>
        {Html.IfAny(image.Caption, caption => Html.Of($"<p>{caption}</p>"))}
        <a class="larger-link" href="{PathToRoot}{image.PagePath}" aria-label="See larger {kind}: {image.Caption ?? descriptionWithoutCaption}">See larger {kind}</a>
        </figcaption>
        </figure>

        """);

    private static string DescribeShape(PublishedImage image) =>
        string.Create(CultureInfo.InvariantCulture, $"--shape: {(double)image.Width / image.Height:0.####}; --full-width: {image.Width}px");

    private static string CreateCorrectionLink(PageLink page, string grampsId, PublishedSite site)
    {
        var subject = Uri.EscapeDataString($"Correction for {page.Title} ({grampsId})");
        return $"mailto:{Uri.EscapeDataString(site.CorrectionsEmailAddress).Replace("%40", "@")}?subject={subject}";
    }
}
