using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Chooses the relative that each person's and family's page leads on to. People's are chosen together, so that following them
/// is a walk through the family. If each page led to the relative with the most to show, two of them would often
/// lead only to each other.
/// </summary>
public sealed class NextPersonChooser
{
    private const int MostEventsToCount = 8;
    private const int ValueOfPortrait = 6;

    private readonly Dictionary<string, PublishedPerson> people;
    private readonly Func<string, Gender> findGender;
    private readonly Dictionary<string, NextPerson> choices = [];
    private readonly HashSet<string> reached = [];

    private NextPersonChooser(IEnumerable<PublishedPerson> people, Func<string, Gender> findGender)
    {
        this.people = people.ToDictionary(person => person.Link.GrampsId);
        this.findGender = findGender;
    }

    /// <param name="findGender">As recorded in Gramps, by Gramps ID. It is asked only about people who have died.</param>
    public static List<PublishedPerson> AddTo(IReadOnlyList<PublishedPerson> people, Func<string, Gender> findGender)
    {
        var chooser = new NextPersonChooser(people, findGender);
        foreach (var person in people.OrderByDescending(IsWorthMeeting).ThenByDescending(MeasureInterest))
        {
            chooser.WalkFrom(person);
        }

        return people.Select(person => person with { Next = chooser.choices.GetValueOrDefault(person.Link.GrampsId) }).ToList();
    }

    /// <summary>
    /// A family leads on to the child with the most to show or, if there is none, to one of the couple. Their own
    /// pages then lead on from there, and never back to a family.
    /// </summary>
    public static List<PublishedFamily> AddTo(IReadOnlyList<PublishedFamily> families, IReadOnlyList<PublishedPerson> people, Func<string, Gender> findGender)
    {
        var chooser = new NextPersonChooser(people, findGender);
        return families.Select(family => family with { Next = chooser.ChooseFor(family) }).ToList();
    }

    private NextPerson? ChooseFor(PublishedFamily family)
    {
        var partners = family.Partners.Select(partner => people[partner.GrampsId]).ToList();
        var owner = partners.All(partner => partner.HasPublicName) ? $"{string.Join(" and ", partners.Select(FindShortName))}’s" : "their";
        var children = family.Children.Select(child => (Link: child, Connection: $"{owner} {Describe(child, "adopted", "daughter", "son", "child")}"));
        var couple = family.Partners.Select(partner => (Link: partner, Connection: DescribeInFamily(family, partner)));
        return FindBest(children) ?? FindBest(couple);

        NextPerson? FindBest(IEnumerable<(PersonLink Link, string Connection)> relatives) => FilterWorthMeeting(relatives)
            .OrderByDescending(relative => MeasureInterest(relative.Person))
            .Select(relative => new NextPerson(relative.Person.Link, relative.Connection))
            .FirstOrDefault();
    }

    private string DescribeInFamily(PublishedFamily family, PersonLink partner)
    {
        if (family.Partners.FirstOrDefault(other => other.GrampsId != partner.GrampsId) is { } other)
        {
            var otherPerson = people[other.GrampsId];
            return family.Marriage is null ? $"{DescribeOwner(otherPerson)} partner"
                : $"who married {DescribeAsObject(otherPerson)}{(family.Marriage.Year is { } year ? $" in {year}" : "")}";
        }

        var parent = Describe(partner, null, "mother", "father", "parent");
        return family.Children.Any(child => child.Relationship is not null) ? "the parent in this family"
            : family.Children is [var onlyChild] && people[onlyChild.GrampsId].HasPublicName ? $"{DescribeOwner(people[onlyChild.GrampsId])} {parent}"
            : $"{parent} of {(family.Children.Count == 1 ? "a child" : $"{family.Children.Count} children")}";
    }

    /// <summary>Goes from relative to relative until it meets someone whose page already leads on.</summary>
    private void WalkFrom(PublishedPerson start)
    {
        for (var person = start; person is not null && !choices.ContainsKey(person.Link.GrampsId);)
        {
            reached.Add(person.Link.GrampsId);
            var current = person;
            var next = FindRelatives(current)
                .OrderBy(relative => LeadsOnlyTo(relative.Person, current))
                .ThenBy(relative => reached.Contains(relative.Person.Link.GrampsId))
                .ThenBy(relative => choices.GetValueOrDefault(relative.Person.Link.GrampsId)?.Person.GrampsId == current.Link.GrampsId)
                .ThenByDescending(relative => MeasureInterest(relative.Person))
                .FirstOrDefault();
            if (next.Person is null)
            {
                return;
            }

            choices[current.Link.GrampsId] = new NextPerson(next.Person.Link, next.Connection);
            person = next.Person;
        }
    }

    /// <summary>True if the walk could only come straight back.</summary>
    private bool LeadsOnlyTo(PublishedPerson person, PublishedPerson other) =>
        FindRelatives(person).All(relative => relative.Person.Link.GrampsId == other.Link.GrampsId);

    /// <summary>Everyone in the closest family worth meeting, and how to describe them. Step and foster relatives would take more explaining.</summary>
    private IEnumerable<(PublishedPerson Person, string Connection)> FindRelatives(PublishedPerson person)
    {
        var owner = DescribeOwner(person);
        var partners = person.Couples.Select(couple => couple.Partner).OfType<PersonLink>().Select(partner => (Link: partner, Connection: DescribePartner(person, partner, owner)));
        var children = person.Couples.SelectMany(couple => couple.Children).Select(child => (Link: child, Connection: $"{owner} {Describe(child, "adopted", "daughter", "son", "child")}"));
        var parents = person.Parents.Select(parent => (Link: parent, Connection: $"{owner} {Describe(parent, "adoptive parent", "mother", "father", "parent")}"));
        var siblings = person.Siblings.Select(sibling => (Link: sibling, Connection: $"{owner} {Describe(sibling, null, "sister", "brother", "sibling")}"));
        return FilterWorthMeeting(partners.Concat(children).Concat(parents).Concat(siblings));
    }

    private IEnumerable<(PublishedPerson Person, string Connection)> FilterWorthMeeting(IEnumerable<(PersonLink Link, string Connection)> relatives) => relatives
        .Where(relative => relative.Link.Relationship is null or "adopted" or "adoptive parent")
        .DistinctBy(relative => relative.Link.GrampsId)
        .Select(relative => (Person: people[relative.Link.GrampsId], relative.Connection))
        .Where(relative => IsWorthMeeting(relative.Person));

    private string DescribePartner(PublishedPerson person, PersonLink partner, string owner)
    {
        var marriage = person.Events.FirstOrDefault(lifeEvent => lifeEvent is { Title: "Marriage", Child: null } && lifeEvent.Partner?.GrampsId == partner.GrampsId);
        return marriage is null ? $"{owner} partner"
            : YearText.DescribeWhen(marriage.Date) is { } when ? $"who married {DescribeAsObject(person)} {when}"
            : $"who married {DescribeAsObject(person)}";
    }

    /// <summary>"Name withheld’s father" would read badly.</summary>
    private static string DescribeOwner(PublishedPerson person) => person.HasPublicName ? $"{FindShortName(person)}’s" : "their";

    private static string DescribeAsObject(PublishedPerson person) => person.HasPublicName ? FindShortName(person) : "them";

    private string Describe(PersonLink relative, string? adoption, string female, string male, string other)
    {
        // Nobody else can be chosen, so nobody else's gender is looked up.
        var gender = IsWorthMeeting(people[relative.GrampsId]) ? findGender(relative.GrampsId) : Gender.Unknown;
        var word = gender switch
        {
            Gender.Female => female,
            Gender.Male => male,
            _ => other,
        };
        return relative.Relationship is null || relative.Relationship != adoption ? word : $"{adoption.Split(' ')[0]} {word}";
    }

    /// <summary>The first given name. The whole name is used if that is only an initial, or could be a surname.</summary>
    public static string FindShortName(PublishedPerson person)
    {
        var name = person.Link.Name;
        var first = name.Split(' ')[0];
        return person.Surname is not { } surname || !$" {name} ".Contains($" {surname} ", StringComparison.Ordinal)
            || name.StartsWith(surname, StringComparison.Ordinal) || first.Length < 2 || first.Contains('.')
            ? name
            : first;
    }

    /// <summary>A page must have more than a name to be worth going to.</summary>
    private static bool IsWorthMeeting(PublishedPerson person) =>
        person is { IsTreatedAsLiving: false, HasPublicName: true } && (person.Summary is not null || person.Portrait is not null);

    private static int MeasureInterest(PublishedPerson person) =>
        (person.Portrait is null ? 0 : ValueOfPortrait) + Math.Min(person.Events.Count, MostEventsToCount) + (person.Notes.Count > 0 ? 1 : 0);
}
