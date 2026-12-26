using Forebears.Generator.Model;
using Forebears.Generator.Rules;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Applies the privacy rules. It turns the full family tree into a <see cref="PublishedSite"/> that contains
/// only what may be shown, and lists what it left out.
/// </summary>
public sealed class PublishedSiteBuilder
{
    private const string NameWithheld = "Name withheld";

    private readonly SiteSettings settings;
    private readonly IReadOnlyDictionary<Person, BranchMembership> memberships;
    private readonly HashSet<Person> livingPeople;
    private readonly AttachmentPublisher attachments;
    private readonly PlacePublisher places;
    private readonly ILookup<string, Person> hiddenPeopleByEventId;
    private readonly ILookup<Person, Family> familiesAsPartner;
    private readonly ILookup<Person, Family> familiesAsChild;
    private readonly Dictionary<Person, PersonLink> links;
    private readonly Dictionary<Family, PublishedFamily> familyPages;

    private PublishedSiteBuilder(
        FamilyTree tree,
        SiteSettings settings,
        IReadOnlyDictionary<Person, BranchMembership> memberships,
        IReadOnlyDictionary<Person, LivingStatus> livingStatuses,
        MediaFolder? mediaFolder)
    {
        this.settings = settings;
        this.memberships = memberships;
        livingPeople = tree.People.Where(person => livingStatuses[person].IsLiving).ToHashSet();
        var hiddenPeople = tree.People.Where(person => person.IsPrivate || livingPeople.Contains(person)).ToList();
        attachments = new AttachmentPublisher(tree, livingPeople, hiddenPeople, mediaFolder);
        places = new PlacePublisher(attachments);
        hiddenPeopleByEventId = hiddenPeople
            .SelectMany(person => person.OwnEvents.Select(lifeEvent => (person, lifeEvent.GrampsId)))
            .ToLookup(pair => pair.GrampsId, pair => pair.person);

        var publicFamilies = tree.Families.Where(family => !family.IsPrivate).ToList();
        familiesAsPartner = publicFamilies
            .SelectMany(family => family.Partners.Distinct().Select(partner => (partner, family)))
            .ToLookup(pair => pair.partner, pair => pair.family);
        familiesAsChild = publicFamilies
            .SelectMany(family => PublicChildren(family).Select(child => (child, family)))
            .ToLookup(pair => pair.child, pair => pair.family);
        links = tree.People.Where(person => !person.IsPrivate).ToDictionary(person => person, CreateLink);
        familyPages = publicFamilies.Where(HasPage).ToDictionary(family => family, PublishFamily);
    }

    /// <param name="mediaFolder">Null leaves out all photos and scans, which is enough for a report.</param>
    public static PublishedSite Build(
        FamilyTree tree,
        SiteSettings settings,
        IReadOnlyDictionary<Person, BranchMembership> memberships,
        IReadOnlyDictionary<Person, LivingStatus> livingStatuses,
        MediaFolder? mediaFolder)
    {
        var builder = new PublishedSiteBuilder(tree, settings, memberships, livingStatuses, mediaFolder);
        var people = builder.links.Keys.Select(builder.PublishPerson).ToList();
        var families = builder.familyPages.Values.ToList();

        // Places can use sources, so source pages come last.
        var placePages = builder.places.CreatePages();
        var sourcePages = builder.attachments.CreateSourcePages();
        builder.attachments.ListHiddenPhotos();
        return new PublishedSite(
            settings.SiteName,
            settings.CorrectionsEmailAddress,
            people,
            families,
            placePages,
            sourcePages,
            ImagePageBuilder.CreatePages(people, families, placePages, sourcePages),
            builder.attachments.ImagesToCopy,
            builder.attachments.Withheld.Distinct().ToList());
    }

    private PublishedPerson PublishPerson(Person person)
    {
        var familyOnly = new PublishedPerson
        {
            Link = links[person],
            Parents = FindParents(person),
            ParentFamilies = familiesAsChild[person].Select(FindInformativePage).OfType<PageLink>().ToList(),
            Couples = FindCouples(person),
            Siblings = FindSiblings(person),
            HalfSiblings = FindHalfSiblings(person),
        };
        if (livingPeople.Contains(person))
        {
            return familyOnly;
        }

        var events = FindPublicEvents(person);

        // Only dates that the page shows are used. An age from a private birth would give its date away.
        var birthDate = events.Select(entry => entry.Event).FirstOrDefault(lifeEvent => lifeEvent.IsBirth)?.Date;
        var deathDate = FindDeathDate(events.Select(entry => entry.Event));
        var gallery = attachments.PublishImages(person.Attachments.Media);
        var eventPhotos = attachments.PublishImages(events.SelectMany(entry => entry.Event.Attachments.Media));
        var familyPhotos = attachments.PublishImages(familiesAsPartner[person].SelectMany(family => family.Attachments.Media));
        var openFamilies = familiesAsPartner[person].Where(family => HiddenPartner(family) is null).ToList();
        return familyOnly with
        {
            Portrait = gallery.FirstOrDefault(),
            Events = events
                .Select(entry => (entry.Event, Published: PublishEvent(entry.Event, entry.Partner, person)))
                .Select(entry => IsAfterDeath(entry.Event, deathDate) ? entry.Published with { IsAfterDeath = true }
                    : entry.Published.Year is null || birthDate is null || entry.Event.IsBirth ? entry.Published
                    : entry.Published with { Age = AgeCalculator.FindAge(birthDate, entry.Event.Date!) })
                .ToList(),
            Photos = gallery.Concat(eventPhotos).Concat(familyPhotos).Distinct().ToList(),
            Notes = attachments.PublishNotes(person.Attachments.Notes),
            NotesAboutFamilies = openFamilies
                .Select(family => new FamilyNotes(LinkToFamily(family).Title, attachments.PublishNotes(family.Attachments.Notes)))
                .Where(family => family.Notes.Count > 0)
                .ToList(),
            Documents = attachments.PublishDocuments(person.Attachments.Citations
                .Concat(events.SelectMany(entry => entry.Event.Attachments.Citations))
                .Concat(openFamilies.SelectMany(family => family.Attachments.Citations)), links[person].Page),
        };
    }

    /// <summary>A family needs a visible partner, and someone else to connect them to.</summary>
    private bool HasPage(Family family)
    {
        var partnerCount = VisiblePartners(family).Count;
        return partnerCount > 0 && partnerCount + PublicChildren(family).Count(links.ContainsKey) > 1;
    }

    /// <summary>Returns null if the family's page would only repeat names, so that no link leads to a dead end.</summary>
    private PageLink? FindInformativePage(Family family) =>
        familyPages.TryGetValue(family, out var page)
        && page.Events.Count + page.Photos.Count + page.Notes.Count + page.Documents.Count > 0
            ? page.Page
            : null;

    private List<Person> VisiblePartners(Family family) => family.Partners.Where(links.ContainsKey).Distinct().ToList();

    private PageLink LinkToFamily(Family family)
    {
        var names = VisiblePartners(family).Select(partner => links[partner].Name).ToList();
        return new PageLink(PageName.ForFamily(family.GrampsId), names.Count == 1 ? $"Family of {names[0]}" : string.Join(" and ", names));
    }

    private PublishedFamily PublishFamily(Family family)
    {
        var partners = VisiblePartners(family);
        var children = PublicChildren(family).Where(links.ContainsKey).ToList();
        var namesOnly = new PublishedFamily
        {
            GrampsId = family.GrampsId,
            Page = LinkToFamily(family),
            Line = FindOnlyLine(children) ?? FindOnlyLine(partners),
            Partners = partners.Select(partner => links[partner]).ToList(),
            Children = children.Select(child => links[child] with { Relationship = DescribeChildOfCouple(family, child) }).ToList(),
        };
        if (HiddenPartner(family) is not null)
        {
            return namesOnly;
        }

        var events = family.Events.Where(lifeEvent => !lifeEvent.IsPrivate && !hiddenPeopleByEventId[lifeEvent.GrampsId].Any())
            .OrderBy(lifeEvent => lifeEvent.Date?.RecordedOrder)
            .ToList();
        return namesOnly with
        {
            Events = events.Select(lifeEvent => PublishEvent(lifeEvent, null, partners[0])).ToList(),
            Photos = attachments.PublishImages(family.Attachments.Media.Concat(events.SelectMany(lifeEvent => lifeEvent.Attachments.Media))),
            Notes = attachments.PublishNotes(family.Attachments.Notes),
            Documents = attachments.PublishDocuments(
                family.Attachments.Citations.Concat(events.SelectMany(lifeEvent => lifeEvent.Attachments.Citations)),
                namesOnly.Page),
        };
    }

    private FamilyLine? FindOnlyLine(IEnumerable<Person> people) =>
        people.Select(person => links[person].Line).OfType<FamilyLine>().Distinct().ToList() is [var onlyLine] ? onlyLine : null;

    /// <summary>Names the parent if the child is, for example, the stepchild of only one of them.</summary>
    private string? DescribeChildOfCouple(Family family, Person child)
    {
        var relationships = family.ParentLinks
            .Where(link => link.Child == child && links.ContainsKey(link.Parent))
            .Select(link => (link.Parent, Text: DescribeParentage(link, "child")))
            .ToList();
        if (relationships.Select(relationship => relationship.Text).Distinct().Count() == 1)
        {
            return relationships[0].Text;
        }

        var differences = relationships
            .Where(relationship => relationship.Text is not null)
            .Select(relationship => $"{relationship.Text} of {links[relationship.Parent].Name}")
            .ToList();
        return differences.Count == 0 ? null : string.Join(", ", differences);
    }

    private PersonLink CreateLink(Person person)
    {
        var mainLine = memberships[person].MainLine;
        var lineNumber = settings.Branches.TakeWhile(branch => branch != mainLine).Count() + 1;
        return new PersonLink(
            person.GrampsId,
            person.PublicName ?? NameWithheld,
            livingPeople.Contains(person) ? null : DescribeLifeDates(person),
            mainLine is null ? null : new FamilyLine(lineNumber, mainLine.DisplayName));
    }

    private string DescribeLifeDates(Person person)
    {
        var birth = FindDate("Birth");
        var death = FindDate("Death");
        return (birth, death) switch
        {
            (null, null) => "Dates not known",
            (not null, null) => $"Born {birth}",
            (null, not null) => $"Died {death}",
            _ when birth == death => $"Born and died {birth}",
            _ => $"{TextFormat.CapitaliseFirst(birth)} to {death}",
        };

        string? FindDate(string eventType) =>
            person.OwnEvents.FirstOrDefault(lifeEvent => lifeEvent.Type == eventType && !lifeEvent.IsPrivate && lifeEvent.Date is not null) is { } dated
                ? attachments.PublishText(dated.Date!.Text, $"The date of event {dated.GrampsId}")
                : null;
    }

    private List<PersonLink> FindParents(Person person) => familiesAsChild[person]
        .SelectMany(family => family.ParentLinks)
        .Where(link => link.Child == person && !link.IsPrivate && links.ContainsKey(link.Parent))
        .DistinctBy(link => link.Parent)
        .Select(link => links[link.Parent] with { Relationship = DescribeParentage(link, "parent") })
        .ToList();

    private List<PublishedCouple> FindCouples(Person person) => familiesAsPartner[person]
        .Select(family =>
        {
            var partner = family.Partners.FirstOrDefault(candidate => candidate != person && links.ContainsKey(candidate));
            var children = PublicChildren(family)
                .Where(links.ContainsKey)
                .Select(child => links[child] with
                {
                    Relationship = family.ParentLinks.FirstOrDefault(link => link.Child == child && link.Parent == person) is { } link
                        ? DescribeParentage(link, "child")
                        : null,
                })
                .ToList();
            return new PublishedCouple(partner is null ? null : links[partner], children, FindInformativePage(family));
        })
        .Where(couple => couple.Partner is not null || couple.Children.Count > 0)
        .ToList();

    /// <summary>Whether a living person was adopted is their own business, so the site does not say.</summary>
    private string? DescribeParentage(ParentLink link, string noun) => link.Relationship switch
    {
        "Stepchild" => $"step{noun}",
        "Foster" => $"foster {noun}",
        "Adopted" when !livingPeople.Contains(link.Child) => noun == "child" ? "adopted" : "adoptive parent",
        _ => null,
    };

    /// <summary>Full siblings come first, then others in the same family, such as foster children.</summary>
    private List<PersonLink> FindSiblings(Person person)
    {
        var ownParents = ParentsByBirthOrAdoption(person);
        return OtherChildrenIn(familiesAsChild[person], person)
            .Select(sibling => (Person: sibling, Parents: ParentsByBirthOrAdoption(sibling)))
            .Where(sibling => ownParents.SetEquals(sibling.Parents) || !ownParents.Overlaps(sibling.Parents))
            .Select(sibling => links[sibling.Person] with
            {
                Relationship = ownParents.SetEquals(sibling.Parents) ? null : "grew up in the same family",
            })
            .OrderBy(sibling => sibling.Relationship is not null)
            .ToList();
    }

    /// <summary>Groups half-siblings by the couple they belong to, in the way that children are grouped by partner.</summary>
    private List<HalfSiblingGroup> FindHalfSiblings(Person person)
    {
        var ownParents = ParentsByBirthOrAdoption(person);
        var alreadyListed = new HashSet<Person>();
        return familiesAsChild[person]
            .Concat(ownParents.SelectMany(parent => familiesAsPartner[parent]))
            .Distinct()
            .Select(family => new HalfSiblingGroup(
                string.Join(" and ", VisiblePartners(family).Select(parent => links[parent].Name)),
                OtherChildrenIn([family], person)
                    .Where(child => ParentsByBirthOrAdoption(child) is var parents && ownParents.Overlaps(parents) && !ownParents.SetEquals(parents))
                    .Where(alreadyListed.Add)
                    .Select(child => links[child])
                    .ToList()))
            .Where(group => group.People.Count > 0)
            .ToList();
    }

    private IEnumerable<Person> OtherChildrenIn(IEnumerable<Family> families, Person person) =>
        families.SelectMany(PublicChildren).Where(child => child != person && links.ContainsKey(child)).Distinct();

    private HashSet<Person> ParentsByBirthOrAdoption(Person person) => familiesAsChild[person]
        .SelectMany(family => family.ParentLinks)
        .Where(link => link.Child == person && link.PassesBranches && !link.IsPrivate)
        .Select(link => link.Parent)
        .ToHashSet();

    /// <summary>Leaves out children whose link to the family is marked private.</summary>
    private static IEnumerable<Person> PublicChildren(Family family) => family.Children
        .Where(child => !family.PrivateChildren.Contains(child))
        .Distinct();

    private Person? HiddenPartner(Family family) =>
        family.Partners.FirstOrDefault(partner => partner.IsPrivate || livingPeople.Contains(partner));

    /// <summary>An event such as a marriage belongs to everyone in it, so it is left out if any of them is living or private.</summary>
    private List<(LifeEvent Event, Person? Partner)> FindPublicEvents(Person person)
    {
        var events = new List<(LifeEvent, Person?)>();
        foreach (var lifeEvent in person.OwnEvents.Where(lifeEvent => !lifeEvent.IsPrivate))
        {
            AddUnlessShared(lifeEvent, null);
        }

        foreach (var family in familiesAsPartner[person])
        {
            var publicEvents = family.Events.Where(lifeEvent => !lifeEvent.IsPrivate).ToList();
            if (HiddenPartner(family) is { } hiddenPartner)
            {
                publicEvents.ForEach(lifeEvent => WithholdEvent(person, lifeEvent, hiddenPartner));
                continue;
            }

            var partner = family.Partners.FirstOrDefault(candidate => candidate != person);
            foreach (var lifeEvent in publicEvents)
            {
                AddUnlessShared(lifeEvent, partner);
            }
        }

        var deathDate = FindDeathDate(events.Select(entry => entry.Item1));
        return events.OrderBy(entry => OrderInLife(entry.Item1, deathDate)).ThenBy(entry => entry.Item1.Date?.RecordedOrder).ToList();

        void AddUnlessShared(LifeEvent lifeEvent, Person? partner)
        {
            if (hiddenPeopleByEventId[lifeEvent.GrampsId].FirstOrDefault() is { } hiddenPerson)
            {
                WithholdEvent(person, lifeEvent, hiddenPerson);
            }
            else
            {
                events.Add((lifeEvent, partner));
            }
        }
    }

    private void WithholdEvent(Person person, LifeEvent lifeEvent, Person hiddenPerson) => attachments.Withheld.Add(new WithheldItem(
        WithheldKind.SharedEvent,
        $"{lifeEvent.Type} event {lifeEvent.GrampsId} on the page of {person}",
        $"it is shared with {hiddenPerson}, who is {(hiddenPerson.IsPrivate ? "private" : "treated as living")}"));

    /// <summary>Keeps birth first and death last even when their dates are missing. Other undated events come just before death.</summary>
    private static int OrderInLife(LifeEvent lifeEvent, EventDate? deathDate) => lifeEvent.Type switch
    {
        "Birth" => 0,
        "Death" => 3,
        "Burial" or "Cremation" => 4,
        "Probate" => 5,
        _ when IsAfterDeath(lifeEvent, deathDate) => 4,
        _ => lifeEvent.Date?.Earliest is null && lifeEvent.Date?.Latest is null ? 2 : 1,
    };

    private static EventDate? FindDeathDate(IEnumerable<LifeEvent> events) => events.FirstOrDefault(lifeEvent => lifeEvent.Type == "Death")?.Date;

    private static bool IsAfterDeath(LifeEvent lifeEvent, EventDate? deathDate) =>
        lifeEvent.Type is "Burial" or "Cremation" or "Probate"
        || (lifeEvent.Type is not ("Birth" or "Death") && lifeEvent.Date?.Earliest > deathDate?.Latest);

    /// <param name="person">Whose page this is for, so that the place's page can list them.</param>
    private PublishedEvent PublishEvent(LifeEvent lifeEvent, Person? partner, Person person)
    {
        var isAutomaticDescription = lifeEvent.Description?.StartsWith($"{lifeEvent.Type} of ", StringComparison.OrdinalIgnoreCase) == true;
        var title = attachments.PublishText(lifeEvent.Type, $"The type of event {lifeEvent.GrampsId}") ?? "Event";
        var dateText = attachments.PublishText(TextFormat.CapitaliseFirst(lifeEvent.Date?.Text), $"The date of event {lifeEvent.GrampsId}");
        var published = new PublishedEvent(
            title,
            partner is null ? null : links[partner],
            dateText,
            places.Publish(lifeEvent.Place),
            isAutomaticDescription ? null : attachments.PublishText(lifeEvent.Description, $"The description of event {lifeEvent.GrampsId}"),
            attachments.PublishNotes(lifeEvent.Attachments.Notes));
        if (dateText is not null)
        {
            published = published with
            {
                Year = lifeEvent.Date!.Year,
                DateBesidesYear = lifeEvent.Date.DetailBesidesYear,
                Start = lifeEvent.Date.WrittenStart,
                End = lifeEvent.Date.WrittenEnd,
                IsDeath = lifeEvent.Type == "Death",
            };
        }

        places.AddEvent(lifeEvent, published, links[person]);
        return published;
    }
}
