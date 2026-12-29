namespace Forebears.Generator.Publishing;

/// <summary>
/// The people with the most to read about on one side of the family, and some facts about that side. Everything is
/// worked out from what the site already shows, so nothing private can affect it. Nobody treated as living is featured.
/// </summary>
/// <param name="People">In order of birth. Empty if there would be only one, so that no page is about a single person.</param>
/// <param name="FirstNames">The most common first names, each shared by at least two people.</param>
/// <param name="BusiestPlace">The place with the most events of people from this line.</param>
public sealed record LineHighlights(
    int PersonCount,
    IReadOnlyList<FeaturedPerson> People,
    EarliestBirth? EarliestBirth,
    LongestLife? LongestLife,
    LargestFamily? LargestFamily,
    IReadOnlyList<NameCount> FirstNames,
    BusiestPlace? BusiestPlace)
{
    private const int MostPeople = 6;
    private const int MostFirstNames = 3;
    private const int FewestChildren = 3;
    private const int FewestPlaceEvents = 3;

    /// <summary>What some records say when a first name is not known.</summary>
    private static readonly HashSet<string> MissingNames = new(["Unknown", "Unnamed"], StringComparer.OrdinalIgnoreCase);

    public static LineHighlights Find(PublishedSite site, FamilyLine line)
    {
        var members = site.People.Where(person => person.HasPublicName && person.Link.Branches.Contains(line.Number)).ToList();
        var deceased = members.Where(person => person.Link.Line == line && !person.IsTreatedAsLiving).ToList();
        return new LineHighlights(
            members.Count,
            FindPeople(deceased),
            FindEarliestBirth(deceased),
            FindLongestLife(deceased),
            FindLargestFamily(site, line),
            FindFirstNames(members.Where(person => person.Link.Line == line)),
            FindBusiestPlace(site, line));
    }

    private static List<FeaturedPerson> FindPeople(IEnumerable<PublishedPerson> people)
    {
        var featured = people
            .Select(person => (Person: person, Amount: MeasureResearch(person)))
            .Where(entry => entry.Amount > 0)
            .OrderByDescending(entry => entry.Amount)
            .Select(entry => new FeaturedPerson(entry.Person, FindBirth(entry.Person)?.Year, FindDeath(entry.Person)?.Year))
            .Where(person => person.BirthYear is not null || person.DeathYear is not null)
            .Take(MostPeople)
            .OrderBy(person => person.BirthYear ?? person.DeathYear)
            .ToList();
        return featured.Count > 1 ? featured : [];
    }

    /// <summary>Births of children do not count, or parents of large families would always come first.</summary>
    private static int MeasureResearch(PublishedPerson person) =>
        person.Events.Count(lifeEvent => lifeEvent.Child is null) + person.Notes.Count + person.Photos.Count + person.Documents.Count;

    private static PublishedEvent? FindBirth(PublishedPerson person) => person.Events.FirstOrDefault(lifeEvent => lifeEvent.IsBirth);

    private static PublishedEvent? FindDeath(PublishedPerson person) => person.Events.FirstOrDefault(lifeEvent => lifeEvent.IsDeath);

    /// <summary>Null unless there are at least two people to compare.</summary>
    private static EarliestBirth? FindEarliestBirth(IEnumerable<PublishedPerson> people) => FirstOfSeveral(people
        .Select(person => (Person: person, Birth: FindBirth(person)))
        .Where(entry => entry.Birth?.Year is not null)
        .OrderBy(entry => entry.Birth!.Year)
        .ThenBy(entry => entry.Birth!.Start?.First)
        .Select(entry => new EarliestBirth(entry.Birth!.Date!, entry.Person.Link)));

    /// <summary>Null unless there are at least two people to compare.</summary>
    private static LongestLife? FindLongestLife(IEnumerable<PublishedPerson> people) => FirstOfSeveral(people
        .Select(person => (Person: person, FindDeath(person)?.Age))
        .Where(entry => entry.Age is not null)
        .OrderByDescending(entry => entry.Age)
        .Select(entry => new LongestLife(entry.Age!.Value, entry.Person.Link)));

    private static TItem? FirstOfSeveral<TItem>(IEnumerable<TItem> items)
        where TItem : class => items.Take(2).ToList() is [var first, _] ? first : null;

    private static LargestFamily? FindLargestFamily(PublishedSite site, FamilyLine line)
    {
        var livingIds = site.People.Where(person => person.IsTreatedAsLiving).Select(person => person.Link.GrampsId).ToHashSet();
        return site.Families
            .Where(family => family.Line == line && !family.Partners.Any(partner => livingIds.Contains(partner.GrampsId)))
            .Select(family => new LargestFamily(family.Children.Count(child => child.Relationship is null), family.Page))
            .Where(family => family.ChildCount >= FewestChildren)
            .MaxBy(family => family.ChildCount);
    }

    private static List<NameCount> FindFirstNames(IEnumerable<PublishedPerson> people) => people
        .Where(person => person.Surname is null || !person.Link.Name.StartsWith(person.Surname, StringComparison.OrdinalIgnoreCase))
        .Select(person => person.Link.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0])
        .Where(name => char.IsLetter(name[0]) && !MissingNames.Contains(name))
        .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
        .Where(group => group.Count() > 1)
        .OrderByDescending(group => group.Count())
        .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
        .Take(MostFirstNames)
        .Select(group => new NameCount(group.Key, group.Count()))
        .ToList();

    private static BusiestPlace? FindBusiestPlace(PublishedSite site, FamilyLine line) => site.Places
        .Select(place => new BusiestPlace(place.Events.Count(placeEvent => placeEvent.People.Any(person => person.Line == line)), place.Page))
        .Where(place => place.EventCount >= FewestPlaceEvents)
        .MaxBy(place => place.EventCount);
}

/// <summary>Someone who has died, with at least one of the two years.</summary>
public sealed record FeaturedPerson(PublishedPerson Person, int? BirthYear, int? DeathYear);

/// <param name="Date">As the person's page words it, such as "About 1841".</param>
public sealed record EarliestBirth(string Date, PersonLink Person);

public sealed record LongestLife(int Age, PersonLink Person);

/// <param name="ChildCount">Leaves out stepchildren, foster children and adopted children.</param>
public sealed record LargestFamily(int ChildCount, PageLink Page);

public sealed record NameCount(string Name, int Count);

public sealed record BusiestPlace(int EventCount, PageLink Page);
