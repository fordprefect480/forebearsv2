using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The map of someone's life, and the list of places beside it. The list holds everything the map shows, and map.ts reads
/// the pins from it. Without JavaScript, or in print, the list stands on its own. A place's page has the same map with
/// one pin and no list, so there the map itself holds the pin.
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
            {RenderStyles()}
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
            {RenderScripts()}
            """);
    }

    /// <summary>The map on a place's page. It says so if the pin is for the larger place around it.</summary>
    public static Html Render(PublishedPlace place)
    {
        if (place.Pin is not { } pin)
        {
            return Html.Empty;
        }

        var largerPlace = place.EnclosedBy.FirstOrDefault(larger => larger.Path == pin.Place.Path);
        var shownName = largerPlace?.Title ?? place.Name;
        return Html.Of($"""
            {RenderStyles()}
            <div class="place-map">
            {(largerPlace is null ? Html.Empty : Html.Of($"<p>The map shows {shownName}, because the exact spot is not recorded.</p>"))}
            <div class="life-map" role="region" aria-label="Map of {shownName}" {RenderPosition(pin)} data-name="{shownName}" hidden></div>
            <noscript><p class="notice">The map needs JavaScript, which is turned off in this browser.</p></noscript>
            </div>
            {RenderScripts()}
            """);
    }

    private static Html RenderStyles() => Html.Of($"""<link rel="stylesheet" href="{PageParts.PathToRoot}assets/leaflet/leaflet.css">""");

    private static Html RenderScripts() => Html.Of($"""
        <script src="{PageParts.PathToRoot}assets/leaflet/leaflet.js" defer></script>
        <script src="{PageParts.PathToRoot}assets/scripts/pin-groups.js" defer></script>
        <script src="{PageParts.PathToRoot}assets/scripts/map.js" defer></script>
        """);

    private static Html RenderPosition(MapPin pin) =>
        Html.Of($"""
        data-latitude="{WriteDegrees(pin.Coordinates.Latitude)}" data-longitude="{WriteDegrees(pin.Coordinates.Longitude)}"
        """);

    private static int CountShown(int count) => count <= MostShown ? count : ShownAtFirst;

    private static Html RenderStop(MapStop stop)
    {
        var events = stop.Events.Select(lifeEvent => RenderEvent(lifeEvent, stop.Pin)).ToList();
        var shownCount = CountShown(events.Count);
        return Html.Of($"""
            <li {RenderPosition(stop.Pin)}>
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
        var title = TimelineParts.RenderEventTitle(lifeEvent, person => Html.Of($"{person.Name}"));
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
