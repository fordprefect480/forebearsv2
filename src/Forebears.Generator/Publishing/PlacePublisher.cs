using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Makes a page for each place used by a published event, and for the larger places around it. A place known only
/// from a hidden event never gets a page, because its name alone could give something away.
/// </summary>
internal sealed class PlacePublisher(AttachmentPublisher attachments)
{
    private static readonly HashSet<string?> TownTypes = ["City", "Town", "Village", "Hamlet", "Locality", "Municipality", "Borough", "Parish"];

    private static readonly HashSet<string?> SmallPlaceTypes = ["Building", "Farm", "Street", "Number", "Neighborhood", "Military Camp"];

    /// <summary>Places too large for a pin, which would point at somewhere in the middle that nobody lived.</summary>
    private static readonly HashSet<string?> PlaceTypesWithoutPin = ["Country", "State", "Region", "County", "Province", "Department", "District", "Federal Subject"];

    private readonly Dictionary<string, Place> publishedPlaces = [];
    private readonly Dictionary<string, List<(LifeEvent Event, PublishedEvent Published, List<PersonLink> People)>> eventsByPlace = [];

    /// <summary>Returns a link titled with the full place name, such as "8 Nut Street, Manchester, England".</summary>
    public PageLink? Publish(Place? place)
    {
        var path = FindVisiblePath(place);
        if (path.Count == 0)
        {
            return null;
        }

        path.ForEach(visiblePlace => AddPage(visiblePlace.Latest));
        return new PageLink(PageName.ForPlace(path[0].GrampsId), string.Join(", ", NameParts(path)));
    }

    /// <summary>Its page says what is around it now, so those places need pages too.</summary>
    private void AddPage(Place latest)
    {
        if (publishedPlaces.TryAdd(latest.GrampsId, latest))
        {
            FindVisiblePath(latest).ForEach(around => AddPage(around.Latest));
        }
    }

    /// <summary>
    /// Returns the town, or the nearest thing to one, and the state or country around it, such as "Wattle Creek, New
    /// South Wales". It leaves out houses, streets and suburbs. Null if only those are known.
    /// </summary>
    public string? DescribeTown(Place? place)
    {
        var path = FindVisiblePath(place);
        var town = path.FirstOrDefault(candidate => TownTypes.Contains(candidate.Type)) ?? path.FirstOrDefault(candidate => !SmallPlaceTypes.Contains(candidate.Type));
        if (town is null)
        {
            return null;
        }

        var around = path.SkipWhile(candidate => candidate != town).Skip(1).ToList();
        var region = around.FirstOrDefault(candidate => candidate.Type == "State")
            ?? around.FirstOrDefault(IsCountry)
            ?? around.FirstOrDefault(candidate => candidate.Type == "Province");
        return region is null ? town.Name : $"{town.Name}, {region.Name}";
    }

    /// <summary>
    /// The pin for a place. A house or street without coordinates of its own uses those of the town around it. Nothing
    /// beyond a place that may not be shown is used.
    /// </summary>
    public MapPin? FindPin(Place? place)
    {
        var path = FindVisiblePath(place);
        var index = path.FindIndex(candidate => candidate.Coordinates is not null || PlaceTypesWithoutPin.Contains(candidate.Type));
        return index < 0 || PlaceTypesWithoutPin.Contains(path[index].Type)
            ? null
            : new MapPin(Publish(path[index])!, DescribeName(path[index])!, path[index].Coordinates!);
    }

    /// <summary>The name in parts.</summary>
    public PlaceName? DescribeName(Place? place)
    {
        var path = FindVisiblePath(place);
        if (path.Count == 0)
        {
            return null;
        }

        var own = NameParts(path)[0];
        var around = path.Skip(IsHouseNumber(path) ? 2 : 1).ToList();
        var larger = around.Where(candidate => candidate.Name != own).ToList();
        var town = TownTypes.Contains(path[0].Type) ? null : larger.FirstOrDefault(candidate => TownTypes.Contains(candidate.Type));
        return new PlaceName(
            own,
            (town ?? larger.FirstOrDefault())?.Name,
            around.Count == 0 ? null : string.Join(", ", around.Select(candidate => candidate.Name)),
            FindCountry(place));
    }

    public string? FindCountry(Place? place) => FindVisiblePath(place).FirstOrDefault(IsCountry)?.Name;

    /// <summary>The names from the place outwards. A house number always keeps its street, because it means nothing without it.</summary>
    private static List<string> NameParts(List<Place> path)
    {
        var names = path.Select(place => place.Name).ToList();
        return IsHouseNumber(path) ? [$"{names[0]} {names[1]}", .. names.Skip(2)] : names;
    }

    private static bool IsHouseNumber(List<Place> path) =>
        path.Count > 1 && (path[0].Type == "Number" || (path[1].Type == "Street" && path[0].Name.All(char.IsAsciiDigit)));

    private static bool IsCountry(Place place) => place.Type == "Country";

    /// <summary>Lists an event on its place's page. A marriage arrives once for each partner, and is listed once.</summary>
    public void AddEvent(LifeEvent lifeEvent, PublishedEvent published, PersonLink person)
    {
        if (published.Place is null || FindVisiblePath(lifeEvent.Place) is not [var place, ..])
        {
            return;
        }

        if (!eventsByPlace.TryGetValue(place.GrampsId, out var events))
        {
            eventsByPlace[place.GrampsId] = events = [];
        }

        var existing = events.FirstOrDefault(entry => entry.Event.GrampsId == lifeEvent.GrampsId);
        if (existing.People is null)
        {
            events.Add((lifeEvent, published, [person]));
        }
        else if (!existing.People.Contains(person))
        {
            existing.People.Add(person);
        }
    }

    /// <param name="peopleByAge">The IDs of everyone, oldest first, to put the people at a group event in order.</param>
    public List<PublishedPlace> CreatePages(IReadOnlyList<string> peopleByAge)
    {
        var positions = peopleByAge.Select((id, index) => (id, index)).ToDictionary(entry => entry.id, entry => entry.index);
        foreach (var (_, _, people) in eventsByPlace.Values.SelectMany(events => events).Where(entry => entry.People.Count > 2))
        {
            people.Sort((first, second) => positions[first.GrampsId].CompareTo(positions[second.GrampsId]));
        }

        var placesByEnclosingPlace = publishedPlaces.Values
            .Where(place => FindVisiblePath(place).Count > 1)
            .ToLookup(place => FindVisiblePath(place)[1].GrampsId);
        return publishedPlaces.Values
            .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
            .Select(place => CreatePage(place, placesByEnclosingPlace[place.GrampsId]) with { Branches = FindBranches(place) })
            .ToList();

        BranchNumbers FindBranches(Place place) => BranchNumbers.Combine(
            (eventsByPlace.GetValueOrDefault(place.GrampsId) ?? [])
                .SelectMany(entry => entry.People)
                .Select(person => person.Branches)
                .Concat(placesByEnclosingPlace[place.GrampsId].Select(FindBranches)));
    }

    private PublishedPlace CreatePage(Place place, IEnumerable<Place> placesWithin)
    {
        var page = LinkByShortName(place);
        var events = eventsByPlace.GetValueOrDefault(place.GrampsId) ?? [];
        return new PublishedPlace(
            place.GrampsId,
            page,
            FindVisiblePath(place).Skip(1).Select(LinkByShortName).ToList(),
            placesWithin.OrderBy(inner => inner.Name, StringComparer.OrdinalIgnoreCase).Select(LinkByShortName).ToList(),
            events
                .OrderBy(entry => entry.Event.Date?.Earliest ?? entry.Event.Date?.Latest ?? DateOnly.MaxValue)
                .Select(entry => new PublishedPlaceEvent(entry.Published.Title, entry.People, entry.Published.Date?.Capitalised, entry.Published.Description))
                .ToList(),
            attachments.PublishImages(place.Attachments.Media),
            attachments.PublishNotes(place.Attachments.Notes),
            attachments.PublishDocuments(place.Attachments.Citations, page))
        {
            Pin = FindPin(place),
        };
    }

    private PageLink LinkByShortName(Place place) => new(PageName.ForPlace(place.GrampsId), NameParts(FindVisiblePath(place))[0]);

    /// <summary>The place and the larger places around it, stopping at the first that is private or names someone hidden.</summary>
    private List<Place> FindVisiblePath(Place? place)
    {
        var path = new List<Place>();
        for (var current = place; current is { IsPrivate: false }; current = current.EnclosedBy)
        {
            // Its page has the latest name, so neither may name someone hidden.
            if (new[] { current.Name, current.Latest.Name }.Distinct().Any(name => attachments.PublishText(name, $"The name of place {current.GrampsId}") is null))
            {
                break;
            }

            path.Add(current);
        }

        return path;
    }
}
