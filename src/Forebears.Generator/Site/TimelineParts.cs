using System.Globalization;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The timeline on people's and families' pages, and how each event on it is worded. <see cref="TimelineBars"/> arranges the bars
/// for periods, and <see cref="TimelineRuns"/> finds the events that share a heading.
/// </summary>
public static class TimelineParts
{
    private const int LongestShortNote = 280;

    /// <summary>Records whose description makes little sense without their type, such as "Plot 14" for a burial.</summary>
    private static readonly HashSet<EventKind> KindsThatNeedNaming =
    [
        EventKind.Birth, EventKind.Marriage, EventKind.Death, EventKind.Baptism, EventKind.Christening,
        EventKind.Burial, EventKind.Cremation, EventKind.Census, EventKind.Probate, EventKind.Will,
    ];

    /// <summary>
    /// Draws a line from the first event to the last, or to the person's death. Later events, such as a burial,
    /// come after the end of the line. Events without a clear year are listed below it.
    /// </summary>
    /// <param name="page">The page it is on, so that an event's photo can lead back to it.</param>
    public static Html Render(IReadOnlyList<PublishedEvent> events, PageLink? page = null)
    {
        var dated = events.Where(lifeEvent => lifeEvent.Year is not null).ToList();
        var undated = events.Where(lifeEvent => lifeEvent.Year is null).ToList();
        var bars = TimelineBars.Arrange(dated.TakeWhile(lifeEvent => !lifeEvent.IsAfterDeath).ToList());
        var laneCount = bars.SelectMany(pieces => pieces).Select(piece => piece.Lane).DefaultIfEmpty(0).Max();
        var endOfLine = dated.LastOrDefault(lifeEvent => !lifeEvent.IsAfterDeath);
        var runs = TimelineRuns.Find(dated);
        var arrivals = FindArrivals(dated);
        return Html.Of($"""
            {(dated.Count == 0 ? Html.Empty : Html.Of($"""
            <ol class="timeline" style="--lanes: {laneCount}">
            {Html.Join(Enumerable.Range(0, dated.Count).Select(RenderRow))}
            </ol>
            """))}
            {(undated.Count == 0 ? Html.Empty : Html.Of($"""
            <h3 class="undated-heading">Without a clear year</h3>
            <ul class="undated">
            {Html.Each(undated, lifeEvent => Html.Of($"""
            <li>
            {RenderEvent("h4", lifeEvent, lifeEvent.Date, page, namesCountry: true)}
            </li>

            """))}
            </ul>
            """))}
            """);

        Html RenderRow(int row)
        {
            if (runs.FirstOrDefault(run => run.FirstRow <= row && row <= run.LastRow) is { } run)
            {
                return row == run.FirstRow ? RenderRun(run) : Html.Empty;
            }

            return RenderDatedEvent("h3", isInRun: false, row, row > 0 ? dated[row - 1] : null);
        }

        Html RenderRun(TimelineRun run)
        {
            return Html.Of($"""
                <li class="event-run">
                <div class="run-heading">
                <h3>{run.Events[0].Title}</h3>
                {Html.IfAny(TimelineRuns.DescribeYears(run), years => Html.Of($"<p>{years}</p>"))}
                </div>
                <ol class="timeline run-events">
                {Html.Join(run.Events.Select((_, index) => RenderDatedEvent("h4", isInRun: true, run.FirstRow + index, index > 0 ? run.Events[index - 1] : null)))}
                </ol>
                {Html.Each(TimelineRuns.FindBarsFromBefore(run, bars), RenderBarPiece)}
                </li>

                """);
        }

        Html RenderDatedEvent(string headingTag, bool isInRun, int row, PublishedEvent? previous)
        {
            var lifeEvent = dated[row];
            var pieces = row < bars.Count ? bars[row] : [];
            var classes = string.Join(" ", new[]
            {
                lifeEvent.IsPeriod && pieces.All(piece => piece.Part != BarPart.Start) ? "period" : null,
                lifeEvent.IsAfterDeath ? "after-death" : null,
                ReferenceEquals(lifeEvent, endOfLine) ? "end-of-line" : null,
            }.Where(name => name is not null));
            var repeatsYear = previous?.Year == lifeEvent.Year;
            // Other dates include the year, so that nobody has to scroll back up to find it.
            var isOnlyTheYearShown = !repeatsYear && lifeEvent.Date == lifeEvent.Year!.Value.ToString(CultureInfo.InvariantCulture);
            return Html.Of($"""
                <li class="{classes}">
                {RenderWhen(lifeEvent, previous)}
                <div class="timeline-details">
                {RenderEvent(headingTag, lifeEvent, isOnlyTheYearShown ? null : lifeEvent.Date, page, namesCountry: arrivals.Contains(row), showsType: !isInRun)}
                </div>
                {Html.Each(pieces, RenderBarPiece)}
                </li>

                """);
        }

        static Html RenderWhen(PublishedEvent lifeEvent, PublishedEvent? previous)
        {
            var repeatsYear = previous?.Year == lifeEvent.Year;
            var repeatsAge = repeatsYear && previous?.Age == lifeEvent.Age;
            return Html.Of($"""
                <div class="timeline-when">
                <p class="timeline-year{(repeatsYear ? " repeated" : "")}">{lifeEvent.Year!.Value.ToString(CultureInfo.InvariantCulture)}</p>
                {Html.IfAny(lifeEvent.Age?.ToString(CultureInfo.InvariantCulture), age => Html.Of($"""<p class="timeline-age{(repeatsAge ? " repeated" : "")}" style="--digits: {age.Length}">Age {age}</p>"""))}
                </div>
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

    /// <summary>
    /// Whether the event is better named by what happened, such as "Furniture maker", than by its type, "Occupation".
    /// </summary>
    private static bool IsNamedByDescription(PublishedEvent lifeEvent) =>
        lifeEvent is { Partner: null, Child: null, Description: not null } && !KindsThatNeedNaming.Contains(lifeEvent.Kind);

    private static Html RenderEventTitle(PublishedEvent lifeEvent) => RenderEventTitle(lifeEvent, person => PageParts.RenderPersonLink(person));

    /// <param name="renderPerson">How to show anyone it names, such as the other person in a marriage.</param>
    public static Html RenderEventTitle(PublishedEvent lifeEvent, Func<PersonLink, Html> renderPerson) => lifeEvent switch
    {
        { Child: { } child } => Html.Of($"{lifeEvent.Title} {(lifeEvent.Kind == EventKind.Adoption ? "" : "of ")}{renderPerson(child)}"),
        { Kind: EventKind.Marriage, Partner: null } => Html.Of($"Married"),
        { Kind: EventKind.Marriage, Partner: { } spouse } => Html.Of($"Married {renderPerson(spouse)}"),
        { Partner: { } partner } => Html.Of($"{lifeEvent.Title} {FindJoiningWord(lifeEvent.Kind)} {renderPerson(partner)}"),
        { Kind: EventKind.Birth } => Html.Of($"Born"),
        { Kind: EventKind.Death } => Html.Of($"Died"),
        _ => Html.Of($"{(IsNamedByDescription(lifeEvent) ? lifeEvent.Description : lifeEvent.Title)}"),
    };

    /// <summary>As in "Engagement to Beatrice Birch".</summary>
    private static string FindJoiningWord(EventKind kind) => kind switch
    {
        EventKind.Engagement => "to",
        EventKind.Divorce or EventKind.Annulment => "from",
        _ => "with",
    };

    /// <param name="date">Null if the title already has it beside it.</param>
    /// <param name="namesCountry">Whether a short place name needs its country, because the event before was in another.</param>
    /// <param name="showsType">False if a heading above it already gives the type of event.</param>
    private static Html RenderEvent(string headingTag, PublishedEvent lifeEvent, string? date, PageLink? page, bool namesCountry, bool showsType = true)
    {
        var title = IsNamedByPlace(lifeEvent) ? RenderPlaceAsTitle(lifeEvent.Place!, lifeEvent.PlaceName!, namesCountry) : RenderEventTitle(lifeEvent);
        var words = Html.Of($"""
            <{headingTag} class="event-title">{title}</{headingTag}>
            {RenderEventDetails(lifeEvent, date, page, namesCountry, showsType)}
            """);

        // Only the first photo, to keep the timeline moving. Any others are with the page's photos.
        return lifeEvent.Photos.Count == 0 ? words : Html.Of($"""
            <div class="event-with-photo">
            <div>
            {words}
            </div>
            {RenderEventPhoto(lifeEvent.Photos[0], lifeEvent.Title, page)}
            </div>
            """);
    }

    private static Html RenderEventDetails(PublishedEvent lifeEvent, string? date, PageLink? page, bool namesCountry, bool showsType)
    {
        var isNamedByDescription = IsNamedByDescription(lifeEvent);
        var isNamedByPlace = IsNamedByPlace(lifeEvent);
        var typeAndDate = (!isNamedByDescription && !isNamedByPlace) || !showsType ? Html.Of($"{date ?? ""}")
            : date is null ? Html.Of($"""<span class="event-type">{lifeEvent.Title}</span>""")
            : Html.Of($"""<span class="event-type">{lifeEvent.Title},</span> {YearText.ContinueSentence(date)}""");
        return Html.Of($"""
            {Html.IfAny(isNamedByDescription ? null : lifeEvent.Description, description => Html.Of($"""<p class="event-about">{description}</p>"""))}
            {(typeAndDate.IsEmpty ? Html.Empty : Html.Of($"""<p class="event-when">{typeAndDate}</p>"""))}
            {Html.IfAny(isNamedByPlace ? null : lifeEvent.Place, place => Html.Of($"""<p class="event-place">{RenderEventPlace(place, lifeEvent.PlaceName, namesCountry)}</p>"""))}
            {RenderSharedWith(lifeEvent)}
            {Html.Each(lifeEvent.Notes, note => RenderEventNote(note, page))}
            {RenderEventSources(lifeEvent)}
            """);
    }

    /// <summary>A home with nothing else recorded is better named by where it was than by "Residence".</summary>
    private static bool IsNamedByPlace(PublishedEvent lifeEvent) =>
        lifeEvent is { Kind: EventKind.Residence, Partner: null, Child: null, Description: null, Place: not null, PlaceName: not null };

    /// <summary>The place itself is the title. Phones add only its town, and larger screens every place around it.</summary>
    private static Html RenderPlaceAsTitle(PageLink place, PlaceName name, bool namesCountry)
    {
        var rest = DescribeShortName(name, namesCountry)[name.Own.Length..];
        return Html.Of($"""<a href="{PageParts.PathToRoot}{place.Path}">{name.Own}{(rest.Length == 0 ? Html.Empty : Html.Of($"""<span class="on-phones">{rest}</span>"""))}</a>{Html.IfAny(name.Around, around => Html.Of($""" <span class="title-around on-larger-screens">{around}</span>"""))}""");
    }

    private static Html RenderEventPlace(PageLink place, PlaceName? name, bool namesCountry) =>
        name is null || DescribeShortName(name, namesCountry) is var shortName && shortName == place.Title
            ? PageParts.RenderLink(place)
            : Html.Of($"""<a href="{PageParts.PathToRoot}{place.Path}"><span class="on-larger-screens">{place.Title}</span><span class="on-phones">{shortName}</span></a>""");

    private static string DescribeShortName(PlaceName name, bool namesCountry) =>
        namesCountry && name.Country is { } country && country != name.Own && country != name.Town ? $"{name.Short}, {country}" : name.Short;

    /// <summary>The rows whose country differs from the last one named, so that a move abroad is clear.</summary>
    private static HashSet<int> FindArrivals(IReadOnlyList<PublishedEvent> events)
    {
        var arrivals = new HashSet<int>();
        string? lastCountry = null;
        for (var row = 0; row < events.Count; row++)
        {
            if (events[row].PlaceName?.Country is { } country && country != lastCountry)
            {
                arrivals.Add(row);
                lastCountry = country;
            }
        }

        return arrivals;
    }

    /// <summary>A long note shows how it starts, and a link opens the rest in place. Line breaks here would show on the page.</summary>
    private static Html RenderEventNote(PublishedNote note, PageLink? page)
    {
        note = note.Slice(0, note.Text.TrimEnd().Length);
        var (start, rest) = ExternalLinks.MeasureShown(note.Text) <= LongestShortNote ? (note, null) : NoteText.Split(note);
        if (string.IsNullOrWhiteSpace(rest?.Text))
        {
            return Html.Of($"""<div class="note">{NoteText.Render(note, page)}</div>""");
        }

        return Html.Of($"""<div class="note"><span class="note-start">{NoteText.Render(start, page)}</span><details class="rest-of-note"><summary><span class="when-closed">Show more</span><span class="when-open">Show less</span><span class="for-screen-readers"> of this note</span></summary>{NoteText.Render(rest, page)}</details></div>""");
    }

    private static Html RenderEventPhoto(PublishedImage photo, string eventTitle, PageLink? page) => Html.Of($"""
        <figure class="event-photo" style="{PageParts.DescribeShape(photo)}">
        <a href="{(page is null ? $"{PageParts.PathToRoot}{photo.PagePath}" : PageParts.ImagePagePath(photo, page))}"><img src="{PageParts.SmallImagePath(photo)}" width="{photo.Width}" height="{photo.Height}" loading="lazy" alt="See larger photo: {photo.Caption ?? eventTitle}"></a>
        {Html.IfAny(photo.Caption, caption => Html.Of($"<figcaption>{caption}</figcaption>"))}
        </figure>

        """);

    private static Html RenderSharedWith(PublishedEvent lifeEvent) => lifeEvent.SharedWith.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <div class="shared-with">
            <p>With</p>
            {PageParts.RenderNames(lifeEvent.SharedWith, lifeEvent.Title)}
            </div>
            """);

    /// <summary>
    /// A quiet line that opens to show what backs the event up. The author and publication details are left to the
    /// Evidence section, to keep this short.
    /// </summary>
    private static Html RenderEventSources(PublishedEvent lifeEvent) => lifeEvent.Sources.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <details class="event-sources">
            <summary>{lifeEvent.Sources.Count} {(lifeEvent.Sources.Count == 1 ? "source" : "sources")}<span class="for-screen-readers"> for {lifeEvent.Title}</span></summary>
            <ul>
            {Html.Each(lifeEvent.Sources, source => Html.Of($"""
            <li>
            <p class="source-name">{PageParts.RenderLink(source.Source)}</p>
            {Html.Each(source.Citations, PageParts.RenderCitation)}
            {PageParts.RenderScanPreview(source)}
            </li>

            """))}
            </ul>
            </details>
            """);
}
