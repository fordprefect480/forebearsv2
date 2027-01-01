using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class PlacePage
{
    public static Html Render(PublishedPlace place, PublishedSite site) => PageParts.RenderPage(
        site,
        place.Page,
        place.GrampsId,
        line: null,
        Html.Of($"""
            <div class="introduction introduction-plain">
            <h1>{place.Name}</h1>
            {(place.EnclosedBy.Count == 0 ? Html.Empty : Html.Of($"<p>In {PageParts.RenderLinks(place.EnclosedBy)}</p>"))}
            </div>
            """),
        [
            new PageSection("events", "What happened here", "Events", Html.Each(place.Events, RenderEvent)),
            new PageSection("map", "Map", "Map", LifeMapParts.Render(place)),
            new PageSection("places", "Places within", "Places", RenderPlacesWithin(place.PlacesWithin)),
            new PageSection("notes", "Notes", "Notes", PageParts.RenderNotes(place.Notes)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(place.Photos, place.Page)),
            new PageSection("evidence", "Evidence", "Evidence", PageParts.RenderDocuments(place.Documents)),
        ],
        place.Branches,
        hasTabs: false);

    private static Html RenderEvent(PublishedPlaceEvent placeEvent) => Html.Of($"""
        <div class="row">
        <p class="event-date">{placeEvent.Date ?? "Date not known"}</p>
        {(placeEvent.People.Count > 2 ? RenderGroupEvent(placeEvent) : RenderEventOfOneOrTwo(placeEvent))}
        </div>

        """);

    private static Html RenderEventOfOneOrTwo(PublishedPlaceEvent placeEvent) => Html.Of($"""
        <div>
        <h3 class="event-title">{Html.Join(placeEvent.People.Select(person => PageParts.RenderPersonLink(person)), " and ")}</h3>
        <p>{placeEvent.Title}</p>
        {RenderDescription(placeEvent)}
        </div>
        """);

    /// <summary>
    /// A heading cannot hold a list, so the event's title is the heading. The styles still show the names first, as
    /// in the other rows.
    /// </summary>
    private static Html RenderGroupEvent(PublishedPlaceEvent placeEvent) => Html.Of($"""
        <div class="group-event">
        <h3>{placeEvent.Title}</h3>
        {PageParts.RenderNames(placeEvent.People, placeEvent.Title)}
        {RenderDescription(placeEvent)}
        </div>
        """);

    private static Html RenderDescription(PublishedPlaceEvent placeEvent) =>
        Html.IfAny(placeEvent.Description, description => Html.Of($"<p>{description}</p>"));

    private static Html RenderPlacesWithin(IReadOnlyList<PageLink> places) => places.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <ul class="relatives link-list">
            {Html.Each(places, place => Html.Of($"<li>{PageParts.RenderLink(place)}</li>"))}
            </ul>
            """);
}
