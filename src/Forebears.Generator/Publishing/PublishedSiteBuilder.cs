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
    private readonly IReadOnlyDictionary<Person, BranchMembership> memberships;
    private readonly Dictionary<BranchSettings, FamilyLine> lines;
    private readonly HashSet<Person> livingPeople;

    /// <summary>Everyone living or private.</summary>
    private readonly HashSet<Person> hiddenPeople;

    private readonly AttachmentPublisher attachments;
    private readonly PlacePublisher places;
    private readonly ILookup<string, Person> hiddenPeopleByEventId;

    /// <summary>Everyone each event belongs to, and whether their own link to it is private.</summary>
    private readonly ILookup<string, (Person Person, bool IsLinkPrivate)> participantsByEventId;

    /// <summary>Events recorded on a family that has a living or private partner.</summary>
    private readonly HashSet<string> eventIdsOfHiddenPartners;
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
        this.memberships = memberships;
        lines = settings.Branches
            .Zip(LineColours.Assign(settings.Branches), (branch, colour) => (branch, colour))
            .Select((entry, index) => (entry.branch, Line: new FamilyLine(index + 1, entry.branch.DisplayName) { Colour = entry.colour }))
            .ToDictionary(entry => entry.branch, entry => entry.Line);
        livingPeople = tree.People.Where(person => livingStatuses[person].IsLiving).ToHashSet();
        hiddenPeople = tree.People.Where(person => person.IsPrivate || livingPeople.Contains(person)).ToHashSet();
        attachments = new AttachmentPublisher(tree, livingPeople, hiddenPeople, mediaFolder, FindLinkInNote);
        places = new PlacePublisher(attachments);
        hiddenPeopleByEventId = hiddenPeople
            .SelectMany(person => person.OwnEvents.Select(lifeEvent => (person, lifeEvent.GrampsId)))
            .ToLookup(pair => pair.GrampsId, pair => pair.person);
        participantsByEventId = tree.People
            .SelectMany(person => person.OwnEvents
                .GroupBy(lifeEvent => lifeEvent.GrampsId)
                .Select(links => (links.Key, Participant: (person, links.Any(lifeEvent => lifeEvent.IsPrivate)))))
            .ToLookup(entry => entry.Key, entry => entry.Participant);
        eventIdsOfHiddenPartners = tree.Families
            .Where(family => HiddenPartner(family) is not null)
            .SelectMany(family => family.Events)
            .Select(lifeEvent => lifeEvent.GrampsId)
            .ToHashSet();

        var publicFamilies = tree.Families.Where(family => !family.IsPrivate).ToList();
        familiesAsPartner = publicFamilies
            .SelectMany(family => family.Partners.Distinct().Select(partner => (partner, family)))
            .ToLookup(pair => pair.partner, pair => pair.family);
        familiesAsChild = publicFamilies
            .SelectMany(family => VisibleChildren(family).Select(child => (child, family)))
            .ToLookup(pair => pair.child, pair => pair.family);
        links = tree.People.Where(person => !person.IsPrivate).ToDictionary(person => person, CreateLink);

        // Families come before people, whose pages link only to families with something to show. The report follows the same order.
        familyPages = publicFamilies.Where(HasPage).ToDictionary(family => family, PublishFamily);
    }

    /// <param name="mediaFolder">Null leaves out all photos and scans, which is enough for a report.</param>
    public static PublishedSite Build(
        FamilyTree tree,
        SiteSettings settings,
        IReadOnlyDictionary<Person, BranchMembership> memberships,
        IReadOnlyDictionary<Person, LivingStatus> livingStatuses,
        int currentYear,
        MediaFolder? mediaFolder)
    {
        var builder = new PublishedSiteBuilder(tree, settings, memberships, livingStatuses, mediaFolder);
        var people = NextPersonChooser.AddTo(builder.links.Keys.Select(builder.PublishPerson).ToList());
        var families = NextPersonChooser.AddTo(builder.familyPages.Values.ToList(), people);
        LivingDetailsCheck.ThrowIfAnyAreShown(people, families, builder.livingPeople.Select(person => person.GrampsId).ToHashSet());

        // Places can use sources, so source pages come last.
        var placePages = builder.places.CreatePages(builder.SortByBirth(builder.links.Keys).Select(person => person.GrampsId).ToList());
        var sourcePages = builder.attachments.CreateSourcePages();
        builder.attachments.ListHiddenPhotos();
        return new PublishedSite(
            settings.SiteName,
            settings.CorrectionsEmailAddress,
            currentYear,
            settings.Branches.Select(branch => builder.lines[branch]).ToList(),
            people,
            families,
            placePages,
            sourcePages,
            ImagePageBuilder.CreatePages(people, families, placePages, sourcePages),
            builder.attachments.ImagesToCopy,
            builder.attachments.Withheld.Distinct().ToList())
        {
            TreeStart = builder.FindTreeStart(settings, tree),
            TreeStartsByLine = settings.Branches.Select(branch => builder.FindLink(branch.StartingPersonGrampsId, tree)!).ToList(),
        };
    }

    /// <summary>The default person may be private. The report warns about that, and the tree opens on the first side's person instead.</summary>
    private PersonLink FindTreeStart(SiteSettings settings, FamilyTree tree) =>
        FindLink(settings.DefaultPersonGrampsId, tree) ?? FindLink(settings.Branches[0].StartingPersonGrampsId, tree)!;

    private PersonLink? FindLink(string grampsId, FamilyTree tree) =>
        links.GetValueOrDefault(tree.People.First(person => person.GrampsId == grampsId));

    private PublishedPerson PublishPerson(Person person)
    {
        var familyOnly = new PublishedPerson
        {
            Link = links[person],
            Surname = person.PublicSurname,
            HasPublicName = person.PublicName is not null,
            Parents = FindParents(person),
            ParentFamilies = familiesAsChild[person].Select(FindInformativePage).OfType<PageLink>().ToList(),
            Couples = FindCouples(person),
            Siblings = FindSiblings(person),
            HalfSiblings = FindHalfSiblings(person),
        };
        if (livingPeople.Contains(person))
        {
            // The owner chose to publish it, so that relatives are "brother" and "aunt" and not "brother or sister".
            return familyOnly with { IsTreatedAsLiving = true, Gender = person.PublicName is null ? Gender.Unknown : person.Gender };
        }

        var events = FindPublicEvents(person);

        // Only dates that the page shows are used. An age from a private birth would give its date away.
        var birthDate = events.FirstOrDefault(entry => entry.IsOwn(EventKind.Birth))?.Event.Date;
        var deathDate = FindDeathDate(events);
        var gallery = attachments.PublishImages(person.Attachments.Media);
        var eventPhotos = attachments.PublishImages(events.SelectMany(entry => entry.Event.Attachments.Media));
        var familyPhotos = attachments.PublishImages(familiesAsPartner[person].SelectMany(family => family.Attachments.Media));
        var openFamilies = familiesAsPartner[person].Where(family => HiddenPartner(family) is null).ToList();
        var published = familyOnly with
        {
            Gender = person.Gender,
            OtherNames = person.OtherPublicNames
                .Select(name => attachments.PublishText(name, $"Another name of person {person.GrampsId}"))
                .OfType<string>()
                .ToList(),
            Portrait = attachments.PublishPortrait(person),
            Events = events
                .Select(entry => (Entry: entry, Published: PublishEvent(entry, person)))
                .Select(entry => IsAfterDeath(entry.Entry, deathDate) ? entry.Published with { IsAfterDeath = true }
                    : entry.Published.Year is null || birthDate is null || entry.Entry.IsOwn(EventKind.Birth) ? entry.Published
                    : entry.Published with { Age = AgeCalculator.FindAge(birthDate, entry.Entry.Event.Date!) })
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
        return published with { Summary = Summarise(published, events) };
    }

    /// <param name="events">In the same order as the published events.</param>
    private string? Summarise(PublishedPerson person, List<PersonalEvent> events)
    {
        var birthplace = events.FirstOrDefault(entry => entry.IsOwn(EventKind.Birth))?.Event.Place;
        var birthCountry = places.FindCountry(birthplace);
        var arrival = events
            .Zip(person.Events, (entry, published) => (Country: places.FindCountry(entry.Event.Place), Event: published, IsArrival: entry.IsOwn(EventKind.Immigration)))
            .FirstOrDefault(entry => entry.IsArrival && entry.Country is not null && birthCountry is not null && entry.Country != birthCountry);
        return LifeSummary.Describe(person, places.DescribeTown(birthplace), arrival.Country is null ? null : (arrival.Country, arrival.Event));
    }

    /// <summary>A family needs a visible partner, and someone else to connect them to.</summary>
    private bool HasPage(Family family)
    {
        var partnerCount = VisiblePartners(family).Count;
        return partnerCount > 0 && partnerCount + VisibleChildren(family).Count() > 1;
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
        var names = NamePartners(family);
        return new PageLink(PageName.ForFamily(family.GrampsId), VisiblePartners(family).Count == 1 ? $"Family of {names}" : names);
    }

    private string NamePartners(Family family) => string.Join(" and ", VisiblePartners(family).Select(partner => links[partner].Name));

    private PublishedFamily PublishFamily(Family family)
    {
        var partners = VisiblePartners(family);
        var children = VisibleChildren(family).ToList();
        var namesOnly = new PublishedFamily
        {
            GrampsId = family.GrampsId,
            Page = LinkToFamily(family),
            Line = FindOnlyLine(children) ?? FindOnlyLine(partners),
            Partners = partners.Select(partner => links[partner]).ToList(),
            Children = children.Select(child => links[child] with { Relationship = DescribeChildOfCouple(family, child) }).ToList(),
            HasLivingPartner = partners.Any(livingPeople.Contains),
        };
        if (HiddenPartner(family) is not null)
        {
            return AddEventsOfLivingPeople(namesOnly, family, []);
        }

        var events = family.Events
            .Where(lifeEvent => !lifeEvent.IsPrivate && FindReasonToWithhold(family, lifeEvent) is null)
            .ToList();
        var published = namesOnly with
        {
            Events = events.Select(lifeEvent => PublishEvent(new PersonalEvent(lifeEvent, null, FindChildOf(family, lifeEvent), IsFromFamily: true), partners[0])).ToList(),
            Photos = attachments.PublishImages(family.Attachments.Media.Concat(events.SelectMany(lifeEvent => lifeEvent.Attachments.Media))),
            Notes = attachments.PublishNotes(family.Attachments.Notes),
            Documents = attachments.PublishDocuments(
                family.Attachments.Citations.Concat(events.SelectMany(lifeEvent => lifeEvent.Attachments.Citations)),
                namesOnly.Page),
        };
        return AddEventsOfLivingPeople(published with { Marriage = FindMarriage(events, published.Events) }, family, events);
    }

    /// <summary>
    /// Adds births, adoptions and marriages of living people, with only the year. They come after the year's other events, in an
    /// order of their own, so that their place in the list does not hint at the day or month.
    /// </summary>
    /// <param name="shownEvents">The events already on the page, which are in the same order as the published ones.</param>
    private PublishedFamily AddEventsOfLivingPeople(PublishedFamily published, Family family, List<LifeEvent> shownEvents)
    {
        var added = family.Events
            .Except(shownEvents)
            .Where(lifeEvent => MayShowYear(family, lifeEvent))
            .Select(lifeEvent => PublishYearOnly(lifeEvent, FindChildOf(family, lifeEvent)))
            .OrderBy(lifeEvent => lifeEvent.Child is null ? 0 : 1)
            .ThenBy(lifeEvent => published.Children.Select(child => child.GrampsId).ToList().IndexOf(lifeEvent.Child?.GrampsId ?? ""))
            .ThenBy(lifeEvent => lifeEvent.Kind == EventKind.Birth ? 0 : 1)
            .ToList();
        var marriage = added.FirstOrDefault(lifeEvent => lifeEvent.Child is null);
        return published with
        {
            Events = EventOrder.Merge(published.Events, added, lifeEvent => lifeEvent.Year),
            Marriage = published.Marriage ?? (marriage is null ? null : new PublishedMarriage(YearText.FindSingleYear(marriage.Date), Town: null)),
        };
    }

    /// <summary>
    /// Only births and adoptions of named children, and marriages. Engagements, separations and divorces are for living
    /// people to share themselves. Nothing is shown if anyone in the family or the event is private, or has a private link to it.
    /// </summary>
    private bool MayShowYear(Family family, LifeEvent lifeEvent)
    {
        var child = FindChildOf(family, lifeEvent);
        return !lifeEvent.IsPrivate
            && (child is null ? lifeEvent.Kind == EventKind.Marriage : lifeEvent.Kind is EventKind.Birth or EventKind.Adoption && child.PublicName is not null)
            && !IsForPrivateChild(family, lifeEvent)
            && !family.Partners.Any(partner => partner.IsPrivate)
            && !participantsByEventId[lifeEvent.GrampsId].Any(participant => participant.IsLinkPrivate || participant.Person.IsPrivate);
    }

    /// <summary>Leaves out the day, month, place, description, notes, photos and sources, and does not list the event on the place's page.</summary>
    private PublishedEvent PublishYearOnly(LifeEvent lifeEvent, Person? child)
    {
        var date = YearText.ShortenSafely(lifeEvent.Date?.Text);
        return new PublishedEvent(lifeEvent.Kind, lifeEvent.Type, Partner: null, TextFormat.CapitaliseFirst(date), Place: null, Description: null, Notes: [])
        {
            Child = child is null ? null : links[child],
            Year = date is null ? null : lifeEvent.Date!.Year,
        };
    }

    /// <param name="events">In the same order as the published events.</param>
    private PublishedMarriage? FindMarriage(List<LifeEvent> events, IReadOnlyList<PublishedEvent> publishedEvents) => events
        .Zip(publishedEvents, (lifeEvent, published) => (lifeEvent.Place, Event: published))
        .Where(entry => entry.Event.IsMarriage)
        .Select(entry => new PublishedMarriage(YearText.FindSingleYear(entry.Event.Date), places.DescribeTown(entry.Place)))
        .FirstOrDefault();

    private FamilyLine? FindOnlyLine(IEnumerable<Person> people) =>
        people.Select(person => links[person].Line).OfType<FamilyLine>().Distinct().ToList() is [var onlyLine] ? onlyLine : null;

    /// <summary>Names the parent if the child is, for example, the stepchild of only one of them.</summary>
    private Relationship? DescribeChildOfCouple(Family family, Person child)
    {
        var relationships = family.ParentLinks
            .Where(link => link.Child == child && links.ContainsKey(link.Parent))
            .Select(link => (link.Parent, Relationship: DescribeAsChild(link)))
            .ToList();
        if (relationships.Select(entry => entry.Relationship).Distinct().Count() == 1)
        {
            return relationships[0].Relationship;
        }

        var differences = relationships
            .Where(entry => entry.Relationship is not null)
            .Select(entry => (entry.Relationship!, links[entry.Parent].Name))
            .ToList();
        return differences.Count == 0 ? null : Relationship.OfChildToEach(differences);
    }

    /// <summary>
    /// Returns null for anyone living or private, and anyone whose names are all private. The note may call them "Annie",
    /// and a link would say who that is.
    /// </summary>
    private PersonLink? FindLinkInNote(Person person) =>
        hiddenPeople.Contains(person) || person.PublicName is null ? null : links[person];

    private PersonLink CreateLink(Person person)
    {
        var mainLine = memberships[person].MainLine;
        return new PersonLink(
            person.GrampsId,
            person.PublicName ?? PublishedSite.NameWithheld,
            livingPeople.Contains(person) ? null : DescribeLifeDates(person),
            mainLine is null ? null : lines[mainLine])
        {
            Branches = BranchNumbers.Of(memberships[person].AllBranches.Select(branch => lines[branch].Number)),
        };
    }

    private string DescribeLifeDates(Person person)
    {
        var birth = FindDate(EventKind.Birth);
        var death = FindDate(EventKind.Death);
        return (birth.Text, death.Text) switch
        {
            (null, null) => PublishedSite.DatesNotKnown,
            (not null, null) => $"Born {birth.Text}",
            (null, not null) => $"Died {death.Text}",
            _ when birth == death => $"Born and died {birth.Text}",
            _ when birth.NeedsWord || death.NeedsWord => $"Born {birth.Text}, died {death.Text}",
            _ => YearText.JoinLifespan(TextFormat.CapitaliseFirst(birth.Text), death.Text),
        };

        (string? Text, bool NeedsWord) FindDate(EventKind kind) =>
            FindPublicDatedEvent(person, kind) is { } dated
                ? (attachments.PublishText(dated.Date!.TextAfterBornOrDied ?? dated.Date.Text, $"The date of event {dated.GrampsId}"), dated.Date.TextAfterBornOrDied is not null)
                : (null, false);
    }

    private static LifeEvent? FindPublicDatedEvent(Person person, EventKind kind) =>
        person.OwnEvents.FirstOrDefault(lifeEvent => lifeEvent.Kind == kind && !lifeEvent.IsPrivate && lifeEvent.Date is not null);

    private IEnumerable<ParentLink> PublicLinksToParents(Person person) => familiesAsChild[person]
        .SelectMany(family => family.ParentLinks)
        .Where(link => link.Child == person && !link.IsPrivate);

    private List<PersonLink> FindParents(Person person) => PublicLinksToParents(person)
        .Where(link => links.ContainsKey(link.Parent))
        .DistinctBy(link => link.Parent)
        .Select(link => links[link.Parent] with { Relationship = DescribeAsParent(link) })
        .ToList();

    private List<PublishedCouple> FindCouples(Person person) => familiesAsPartner[person]
        .Select(family =>
        {
            var partner = family.Partners.FirstOrDefault(candidate => candidate != person && links.ContainsKey(candidate));
            var children = VisibleChildren(family)
                .Select(child => links[child] with
                {
                    Relationship = family.ParentLinks.FirstOrDefault(link => link.Child == child && link.Parent == person) is { } link
                        ? DescribeAsChild(link)
                        : null,
                })
                .ToList();
            return new PublishedCouple(partner is null ? null : links[partner], children, FindInformativePage(family));
        })
        .Where(couple => couple.Partner is not null || couple.Children.Count > 0)
        .ToList();

    private Relationship? DescribeAsChild(ParentLink link) => FindKindToShow(link) is { } kind ? Relationship.OfChild(kind) : null;

    private Relationship? DescribeAsParent(ParentLink link) => FindKindToShow(link) is { } kind ? Relationship.OfParent(kind) : null;

    /// <summary>
    /// Null if the site says nothing. Whether a living person was adopted is their own business. An unknown or
    /// other relationship also has no label, so it looks the same as one by birth.
    /// </summary>
    private RelationshipKind? FindKindToShow(ParentLink link) => link.Kind switch
    {
        ParentageKind.Step => RelationshipKind.Step,
        ParentageKind.Foster => RelationshipKind.Foster,
        ParentageKind.Adopted when !livingPeople.Contains(link.Child) => RelationshipKind.Adoption,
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
                Relationship = ownParents.SetEquals(sibling.Parents) ? null : Relationship.SameHome,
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
                NamePartners(family),
                OtherChildrenIn([family], person)
                    .Where(child => ParentsByBirthOrAdoption(child) is var parents && ownParents.Overlaps(parents) && !ownParents.SetEquals(parents))
                    .Where(alreadyListed.Add)
                    .Select(child => links[child])
                    .ToList()))
            .Where(group => group.People.Count > 0)
            .ToList();
    }

    private IEnumerable<Person> OtherChildrenIn(IEnumerable<Family> families, Person person) =>
        SortByBirth(families.SelectMany(VisibleChildren).Where(child => child != person).Distinct());

    private HashSet<Person> ParentsByBirthOrAdoption(Person person) => PublicLinksToParents(person)
        .Where(link => link.PassesBranches)
        .Select(link => link.Parent)
        .ToHashSet();

    /// <summary>Leaves out children who are private, and those whose link to the family is.</summary>
    private IEnumerable<Person> VisibleChildren(Family family) =>
        SortByBirth(family.Children.Where(child => !child.IsPrivate && !family.PrivateChildren.Contains(child)).Distinct());

    /// <summary>
    /// Puts people without a published birth year last, in the order they have in Gramps. That includes living people,
    /// because a place among dated brothers and sisters would give away roughly when they were born.
    /// </summary>
    private IEnumerable<Person> SortByBirth(IEnumerable<Person> people) => people
        .Select(person => (Person: person, Birth: hiddenPeople.Contains(person) ? null : FindPublicDatedEvent(person, EventKind.Birth)?.Date))
        .OrderBy(entry => entry.Birth?.Year is null)
        .ThenBy(entry => entry.Birth?.RecordedOrder)
        .Select(entry => entry.Person);

    private Person? HiddenPartner(Family family) => family.Partners.FirstOrDefault(hiddenPeople.Contains);

    /// <summary>
    /// A person's own event stays on their page even if someone living or private shared it, because the page never
    /// says so. A birth or marriage does not, because its date is theirs too. Nor does an event recorded on a family
    /// with a living or private partner.
    /// </summary>
    private List<PersonalEvent> FindPublicEvents(Person person)
    {
        var events = new List<PersonalEvent>();
        foreach (var lifeEvent in person.OwnEvents.Where(lifeEvent => !lifeEvent.IsPrivate))
        {
            var mustNotBeShared = lifeEvent.IsBirthOrMarriage || eventIdsOfHiddenPartners.Contains(lifeEvent.GrampsId);
            AddUnless(mustNotBeShared ? FindReasonIfShared(lifeEvent) : null, new PersonalEvent(lifeEvent, null, null, IsFromFamily: false));
        }

        foreach (var family in familiesAsPartner[person])
        {
            var partner = family.Partners.FirstOrDefault(candidate => candidate != person);
            foreach (var lifeEvent in family.Events.Where(lifeEvent => !lifeEvent.IsPrivate))
            {
                var child = FindChildOf(family, lifeEvent);
                AddUnless(FindReasonToWithhold(family, lifeEvent), new PersonalEvent(lifeEvent, child is null ? partner : null, child, IsFromFamily: true));
            }
        }

        return PutInLifeOrder(events);

        void AddUnless(string? reasonToWithhold, PersonalEvent entry)
        {
            if (reasonToWithhold is null)
            {
                events.Add(entry);
            }
            else
            {
                attachments.Withhold(WithheldKind.SharedEvent, $"{entry.Event.Type} event {entry.Event.GrampsId} on the page of {person}", reasonToWithhold);
            }
        }
    }

    /// <summary>
    /// Why an event recorded on a family may not be shown in full, on the family's page or a partner's. Null if it may.
    /// Private events are never shown, and need no reason.
    /// </summary>
    private string? FindReasonToWithhold(Family family, LifeEvent lifeEvent) =>
        HiddenPartner(family) is { } hiddenPartner ? DescribeSharing(hiddenPartner)
        : IsForPrivateChild(family, lifeEvent) ? $"it belongs to {FindChildOf(family, lifeEvent)}, and a link to them is private"
        : FindReasonIfShared(lifeEvent);

    /// <summary>Null unless the event also belongs to someone living or private.</summary>
    private string? FindReasonIfShared(LifeEvent lifeEvent) =>
        hiddenPeopleByEventId[lifeEvent.GrampsId].FirstOrDefault() is { } hiddenPerson ? DescribeSharing(hiddenPerson) : null;

    private static string DescribeSharing(Person hiddenPerson) => $"it is shared with {AttachmentPublisher.DescribeHiddenPerson(hiddenPerson)}";

    /// <summary>
    /// A life starts with birth, and its line on the page ends with death, wherever they are in Gramps. Between them, and
    /// after death, the person's own events keep their Gramps order.
    /// </summary>
    private static List<PersonalEvent> PutInLifeOrder(List<PersonalEvent> events)
    {
        var deathDate = FindDeathDate(events);

        // Such as the cause of death, which the owner may have put after it.
        var partsOfDeath = events
            .Where(entry => !entry.IsFromFamily)
            .SkipWhile(entry => !entry.IsOwn(EventKind.Death))
            .Where(entry => deathDate?.Start is { } day && entry.Event.Date?.Start == day)
            .ToHashSet();
        return events
            .GroupBy(FindPart)
            .OrderBy(part => part.Key)
            .SelectMany(part => EventOrder.Merge(
                part.Where(entry => !entry.IsFromFamily).ToList(),
                part.Where(entry => entry.IsFromFamily),
                entry => entry.Event.Date is { Year: not null } date ? date.RecordedOrder : ((int, int, int)?)null))
            .ToList();

        LifePart FindPart(PersonalEvent entry) =>
            entry.IsOwn(EventKind.Birth) ? LifePart.Birth
            : IsAfterDeath(entry, deathDate) ? LifePart.AfterDeath
            : entry.IsOwn(EventKind.Death) || partsOfDeath.Contains(entry) ? LifePart.Death
            : LifePart.Life;
    }

    /// <summary>The parts of a person's timeline, in order.</summary>
    private enum LifePart
    {
        Birth,
        Life,
        Death,
        AfterDeath,
    }

    /// <summary>Gramps users often record a child's birth on the parents' family as well as on the child.</summary>
    private static Person? FindChildOf(Family family, LifeEvent lifeEvent) =>
        family.Children.FirstOrDefault(child => child.OwnEvents.Any(own => own.GrampsId == lifeEvent.GrampsId));

    /// <summary>Naming the child would give away a private link, either to the family or to the event.</summary>
    private static bool IsForPrivateChild(Family family, LifeEvent lifeEvent) =>
        FindChildOf(family, lifeEvent) is { } child
        && (family.PrivateChildren.Contains(child) || child.OwnEvents.Any(own => own.GrampsId == lifeEvent.GrampsId && own.IsPrivate));

    /// <summary>The other main participants who may be named.</summary>
    private List<PersonLink> FindOthersAt(LifeEvent lifeEvent, Person person) =>
        SortByBirth(participantsByEventId[lifeEvent.GrampsId]
                .Where(participant => !participant.IsLinkPrivate && !hiddenPeople.Contains(participant.Person) && participant.Person != person)
                .Select(participant => participant.Person))
            .Select(other => links[other])
            .ToList();

    /// <summary>
    /// Tells the owner who the event's pages do not mention. Text such as "Household of seven" could still hint at
    /// them, and only the owner can judge that, so the report quotes it.
    /// </summary>
    private void ReportUnnamedPeople(LifeEvent lifeEvent, PublishedEvent published)
    {
        var unnamed = participantsByEventId[lifeEvent.GrampsId]
            .Where(participant => participant.IsLinkPrivate || hiddenPeople.Contains(participant.Person))
            .Select(participant => hiddenPeople.Contains(participant.Person)
                ? AttachmentPublisher.DescribeHiddenPerson(participant.Person)
                : $"{participant.Person}, whose link to it is private")
            .ToList();
        if (unnamed.Count == 0)
        {
            return;
        }

        var shownText = published.Sources
            .SelectMany(source => source.Citations)
            .Select(citation => citation.Title)
            .Prepend(published.Description)
            .OfType<string>()
            .Select(text => $"\"{text}\"")
            .ToList();
        attachments.Withhold(
            WithheldKind.UnnamedAtSharedEvent,
            $"{lifeEvent.Type} event {lifeEvent.GrampsId}",
            $"it does not mention {string.Join("; or ", unnamed)}{(shownText.Count == 0 ? "" : $". This text is still shown: {string.Join(", ", shownText)}")}");
    }

    private static EventDate? FindDeathDate(IEnumerable<PersonalEvent> events) => events.FirstOrDefault(entry => entry.IsOwn(EventKind.Death))?.Event.Date;

    private static bool IsAfterDeath(PersonalEvent entry, EventDate? deathDate) =>
        // A probate from before they died was for someone else.
        (entry.IsOwn(EventKind.Burial, EventKind.Cremation, EventKind.Probate) && !(entry.Event.Date?.Latest < deathDate?.Earliest)) || (!entry.IsOwn(EventKind.Birth, EventKind.Death) && entry.Event.Date?.Earliest > deathDate?.Latest);

    /// <param name="person">Whose page this is for, so that the place's page can list them.</param>
    private PublishedEvent PublishEvent(PersonalEvent entry, Person person)
    {
        var (lifeEvent, partner, child, _) = entry;
        var isAutomaticDescription = lifeEvent.Description?.StartsWith($"{lifeEvent.Type} of ", StringComparison.OrdinalIgnoreCase) == true;
        var (kind, title) = attachments.PublishText(lifeEvent.Type, $"The type of event {lifeEvent.GrampsId}") is { } type ? (lifeEvent.Kind, type) : (EventKind.Other, "Event");
        var dateText = attachments.PublishText(TextFormat.CapitaliseFirst(lifeEvent.Date?.Text), $"The date of event {lifeEvent.GrampsId}");
        if (entry.IsFromFamily && lifeEvent.Kind == EventKind.Birth && child is null)
        {
            // No child in Gramps has this event, so all we know is that one was born.
            (kind, title, partner) = (EventKind.Other, "Birth of a child", null);
        }

        var published = new PublishedEvent(
            kind,
            title,
            partner is null ? null : links[partner],
            dateText,
            places.Publish(lifeEvent.Place),
            isAutomaticDescription ? null : attachments.PublishText(lifeEvent.Description, $"The description of event {lifeEvent.GrampsId}"),
            attachments.PublishNotes(lifeEvent.Attachments.Notes))
        {
            PlaceName = places.DescribeName(lifeEvent.Place),
            Pin = places.FindPin(lifeEvent.Place),
            Child = child is null ? null : links[child],
            Photos = attachments.PublishImages(lifeEvent.Attachments.Media),
            Sources = attachments.PublishEventSources(lifeEvent),
            SharedWith = entry.IsFromFamily ? [] : FindOthersAt(lifeEvent, person),
        };
        if (!entry.IsFromFamily)
        {
            ReportUnnamedPeople(lifeEvent, published);
        }

        if (dateText is not null)
        {
            published = published with
            {
                Year = lifeEvent.Date!.Year,
                Start = lifeEvent.Date.WrittenStart,
                End = lifeEvent.Date.WrittenEnd,
                IsBirth = entry.IsOwn(EventKind.Birth),
                IsDeath = entry.IsOwn(EventKind.Death),
            };
        }

        places.AddEvent(lifeEvent, published, links[child ?? person]);
        return published;
    }

    /// <summary>An event as it belongs on one person's or family's page.</summary>
    /// <param name="Partner">Whoever shared it, such as the other person in a marriage.</param>
    /// <param name="Child">The child it happened to, if it was not the person or couple themselves.</param>
    private sealed record PersonalEvent(LifeEvent Event, Person? Partner, Person? Child, bool IsFromFamily)
    {
        /// <summary>A birth or death from a family is never the birth or death of the person whose page it is on.</summary>
        public bool IsOwn(params EventKind[] kinds) => !IsFromFamily && kinds.Contains(Event.Kind);
    }
}
