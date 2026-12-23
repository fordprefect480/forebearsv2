using Forebears.Generator.Model;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Tests;

/// <summary>Builds small family trees for tests without writing XML.</summary>
internal sealed class TreeBuilder
{
    private readonly List<Person> people = [];
    private readonly List<Family> families = [];

    public static readonly SiteSettings Settings = new()
    {
        Branches = Enumerable.Range(1, 4)
            .Select(number => new BranchSettings
            {
                DisplayName = $"Line {number}",
                GrampsTags = [$"TAG {number}"],
                StartingPersonGrampsId = $"start{number}",
            })
            .ToList(),
        DefaultPersonGrampsId = "start1",
        AssumeLivingIfBornWithinYears = 110,
        CorrectionsEmailAddress = "me@example.com",
    };

    public Person AddPerson(string id, int? tag = null, Gender gender = Gender.Unknown, LifeEvent[]? events = null) =>
        AddPersonWithTags(id, tag is null ? [] : [$"TAG {tag}"], gender, events);

    public Person AddPersonWithTags(string id, string[] tags, Gender gender = Gender.Unknown, LifeEvent[]? events = null)
    {
        var person = new Person
        {
            GrampsId = id,
            DisplayName = id,
            Gender = gender,
            IsPrivate = false,
            TagNames = tags,
            OwnEvents = events ?? [],
        };
        people.Add(person);
        return person;
    }

    public void AddFamily(Person? father, Person? mother, params Person[] children) =>
        AddFamilyWithRelationships(father, mother, "Birth", "Birth", children);

    public void AddFamilyWithRelationships(Person? father, Person? mother, string toFather, string toMother, params Person[] children) =>
        AddFamilyWithEvents(father, mother, [], toFather, toMother, children);

    public void AddFamilyWithEvents(
        Person? father, Person? mother, LifeEvent[] events, string toFather = "Birth", string toMother = "Birth", params Person[] children)
    {
        var familyId = $"F{families.Count + 1}";
        var links = new List<ParentLink>();
        foreach (var child in children)
        {
            if (father is not null)
            {
                links.Add(new ParentLink(child, father, ParentRole.Father, toFather, familyId));
            }

            if (mother is not null)
            {
                links.Add(new ParentLink(child, mother, ParentRole.Mother, toMother, familyId));
            }
        }

        families.Add(new Family
        {
            GrampsId = familyId,
            IsPrivate = false,
            Father = father,
            Mother = mother,
            Events = events,
            ParentLinks = links,
        });
    }

    public FamilyTree Build() => new()
    {
        People = people,
        Families = families,
        EventCount = 0,
        TagNames = new HashSet<string> { "TAG 1", "TAG 2", "TAG 3", "TAG 4" },
        Problems = [],
    };
}
