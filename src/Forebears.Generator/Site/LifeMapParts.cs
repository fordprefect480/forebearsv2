using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The map of someone's life, and the list of places beside it. The list holds everything the map shows, and map.ts reads
/// the pins from it. Without JavaScript, or in print, the list stands on its own.
/// </summary>
public static class LifeMapParts
{
    /// <summary>A longer list shows only its first few, because a button for one or two more would take as much room.</summary>
    private const int MostShown = 6;
    private const int ShownAtFirst = 5;

    public static Html Render(PublishedPerson person)
    {
        var stops = LifeMap.FindStops(person.Events);
        if (stops.Count == 0)
        {
            return Html.Empty;
        }

        var places = stops.Select(RenderStop).ToList();
        var shownCount = CountShown(places.Count);
        return Html.Of($"""
            <link rel="stylesheet" href="{PageParts.PathToRoot}assets/leaflet/leaflet.css">
            <div class="life-map" role="region" aria-label="Map of places in the life of {person.Link.Name}" hidden></div>
            <div class="life-places">
            <ol>
            {Html.Join(places.Take(shownCount))}
            </ol>
            {(places.Count == shownCount ? Html.Empty : Html.Of($"""
            <details class="more-places">
            <summary class="button"><span class="when-closed">Show all {places.Count} places</span><span class="when-open">Show fewer places</span></summary>
            <ol start="{shownCount + 1}">
            {Html.Join(places.Skip(shownCount))}
            </ol>
            </details>
            """))}
            </div>
            <script src="{PageParts.PathToRoot}assets/leaflet/leaflet.js" defer></script>
            <script src="{PageParts.PathToRoot}assets/scripts/pin-groups.js" defer></script>
            <script src="{PageParts.PathToRoot}assets/scripts/map.js" defer></script>
            """);
    }

    private static int CountShown(int count) => count <= MostShown ? count : ShownAtFirst;

    private static Html RenderStop(MapStop stop)
    {
        var events = stop.Events.Select(lifeEvent => RenderEvent(lifeEvent, stop.Pin)).ToList();
        var shownCount = CountShown(events.Count);
        return Html.Of($"""
            <li data-latitude="{WriteDegrees(stop.Pin.Coordinates.Latitude)}" data-longitude="{WriteDegrees(stop.Pin.Coordinates.Longitude)}">
                        <div class="life-place">
            <p class="life-place-name">{RenderName(stop.Pin.Place)}</p>
            <ul>
            {Html.Join(events.Take(shownCount))}
            </ul>
            {(events.Count == shownCount ? Html.Empty : Html.Of($"""
            <details class="more-at-place">
            <summary><span class="when-closed">Show {events.Count - shownCount} more</span><span class="when-open">Show fewer</span><span class="for-screen-readers"> events in {stop.Pin.Place.Title}</span></summary>
            <ul>
            {Html.Join(events.Skip(shownCount))}
            </ul>
            </details>
            """))}
            </div>
            </li>

            """);
    }

    private static Html RenderEvent(PublishedEvent lifeEvent, MapPin pin)
    {
        var title = PageParts.RenderEventTitle(lifeEvent, person => Html.Of($"{person.Name}"));
        var facts = DescribeFacts(lifeEvent, pin);
        var separator = title.ToString().TrimEnd().EndsWith('.') ? " " : ", ";
        return Html.Of($"""
            <li>{title}{(facts.Length == 0 ? Html.Empty : Html.Of($"""<span class="life-place-separator">{separator}</span><span class="life-place-facts">{facts}</span>"""))}</li>

            """);
    }

    /// <summary>The date, then the house or other small place if the pin is for the town around it.</summary>
    private static string DescribeFacts(PublishedEvent lifeEvent, MapPin pin)
    {
        var smallerPlace = lifeEvent.Place is { } place && place.Path != pin.Place.Path ? SplitName(place).Name : null;
        return string.Join(", ", new[] { lifeEvent.Date is null ? null : YearText.ContinueSentence(lifeEvent.Date), smallerPlace }.OfType<string>());
    }

    /// <summary>Puts the place itself first and the larger places around it, which repeat from pin to pin, in quieter text.</summary>
    private static Html RenderName(PageLink place)
    {
        var (name, around) = SplitName(place);
        return Html.Of($"""{PageParts.RenderLink(place with { Title = name })}{Html.IfAny(around, larger => Html.Of($""" <span class="life-place-around">{larger}</span>"""))}""");
    }

    private static (string Name, string? Around) SplitName(PageLink place) =>
        place.Title.Split(", ", 2) is [var name, var around] ? (name, around) : (place.Title, null);

    private static string WriteDegrees(double degrees) => degrees.ToString("0.######", CultureInfo.InvariantCulture);
}
