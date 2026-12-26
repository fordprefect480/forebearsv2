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
            new PageSection("places", "Places within", "Places", RenderPlacesWithin(place.PlacesWithin)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(place.Photos, place.Name)),
            new PageSection("notes", "Notes", "Notes", PageParts.RenderNotes(place.Notes)),
            new PageSection("evidence", "Evidence", "Evidence", PageParts.RenderDocuments(place.Documents)),
        ],
        place.Branches);

    private static Html RenderEvent(PublishedPlaceEvent placeEvent) => PageParts.RenderEvent(
        placeEvent.Date,
        Html.Join(placeEvent.People.Select(person => PageParts.RenderPersonLink(person)), " and "),
        Html.Of($"""
            <p>{placeEvent.Title}</p>
            {Html.IfAny(placeEvent.Description, description => Html.Of($"<p>{description}</p>"))}
            """));

    private static Html RenderPlacesWithin(IReadOnlyList<PageLink> places) => places.Count == 0
        ? Html.Empty
        : Html.Of($"""
            <ul class="relatives link-list">
            {Html.Each(places, place => Html.Of($"<li>{PageParts.RenderLink(place)}</li>"))}
            </ul>
            """);
}
