using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>One pin on the map of someone's life.</summary>
/// <param name="Place">The place at the pin, which may be the town around the place of an event.</param>
/// <param name="Name">The name of that place in parts.</param>
public sealed record MapPin(PageLink Place, PlaceName Name, Coordinates Coordinates);

/// <summary>A pin, and what happened there.</summary>
public sealed record MapStop(MapPin Pin, IReadOnlyList<PublishedEvent> Events);

/// <summary>Chooses what goes on the map of someone's life.</summary>
public static class LifeMap
{
    private const int FewestStops = 2;

    /// <summary>
    /// The places in the order the person first had an event there. Empty if there is only one, because a map of a single
    /// place says nothing that its name does not.
    /// </summary>
    /// <param name="events">The events already on the person's page, so that the map can never say more than it does.</param>
    public static IReadOnlyList<MapStop> FindStops(IEnumerable<PublishedEvent> events)
    {
        var stops = events
            .Where(lifeEvent => lifeEvent.Pin is not null)
            .GroupBy(lifeEvent => lifeEvent.Pin!.Coordinates)
            .Select(group => new MapStop(group.First().Pin!, group.ToList()))
            .ToList();
        return stops.Count < FewestStops ? [] : stops;
    }
}
