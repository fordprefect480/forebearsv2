using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using Forebears.Generator.Model;

namespace Forebears.Generator.Gramps;

/// <summary>Reads a Gramps XML export, gzipped or plain, into a <see cref="FamilyTree"/>.</summary>
public sealed class GrampsXmlReader
{
    private readonly XElement root;
    private readonly XNamespace grampsNamespace;
    private readonly List<string> problems = [];
    private readonly List<SkippedEventLink> skippedEventLinks = [];
    private readonly Dictionary<string, Note> notesByHandle = [];
    private readonly Dictionary<string, MediaItem> mediaByHandle = [];
    private readonly Dictionary<string, Source> sourcesByHandle = [];
    private readonly Dictionary<string, Citation> citationsByHandle = [];
    private readonly Dictionary<string, DatedPlace> placesByHandle = [];

    private GrampsXmlReader(XElement root)
    {
        this.root = root;
        grampsNamespace = root.Name.Namespace;
    }

    public static FamilyTree ReadFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new UserFacingException($"The Gramps export was not found: {path}");
        }

        using var stream = File.OpenRead(path);
        return Read(stream);
    }

    /// <param name="stream">A seekable stream, so that its first bytes can show whether it is gzipped.</param>
    public static FamilyTree Read(Stream stream)
    {
        XElement? root;
        try
        {
            using var content = IsGzipped(stream) ? new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true) : stream;
            // Ignoring the DTD and removing the resolver means nothing outside the file is ever loaded.
            var xmlSettings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
            using var xmlReader = XmlReader.Create(content, xmlSettings);
            root = XDocument.Load(xmlReader).Root;
        }
        catch (Exception exception) when (exception is XmlException or InvalidDataException)
        {
            throw new UserFacingException(
                $"The export is not readable Gramps XML. In Gramps, choose Export and then \"Gramps XML\", not a package or backup. {exception.Message}");
        }

        if (root is null || root.Name.LocalName != "database" || !root.Name.NamespaceName.StartsWith("http://gramps-project.org/xml/", StringComparison.Ordinal))
        {
            throw new UserFacingException("The file is XML, but not a Gramps export.");
        }

        return new GrampsXmlReader(root).ReadTree();
    }

    private static bool IsGzipped(Stream stream)
    {
        var isGzipped = stream.ReadByte() == 0x1f && stream.ReadByte() == 0x8b;
        stream.Position = 0;
        return isGzipped;
    }

    private FamilyTree ReadTree()
    {
        var tagNamesByHandle = Records("tags", "tag").ToDictionary(Handle, tag => (string?)tag.Attribute("name") ?? "");
        ReadAttachableRecords();
        ReadPlaces();
        var eventsByHandle = Records("events", "event").ToDictionary(Handle, ReadEvent);
        var peopleByHandle = Records("people", "person").ToDictionary(Handle, element => ReadPerson(element, tagNamesByHandle, eventsByHandle));
        var families = Records("families", "family").Select(element => ReadFamily(element, peopleByHandle, eventsByHandle)).ToList();

        return new FamilyTree
        {
            People = peopleByHandle.Values.ToList(),
            Families = families,
            EventCount = eventsByHandle.Count,
            TagNames = tagNamesByHandle.Values.ToHashSet(),
            Problems = problems,
            SkippedEventLinks = skippedEventLinks,
            Media = mediaByHandle.Values.ToList(),
            Sources = sourcesByHandle.Values.ToList(),
            Citations = citationsByHandle.Values.ToList(),
            RecordsByHandle = ReadLinkedRecords(),
        };
    }

    private LifeEvent ReadEvent(XElement element)
    {
        var date = GrampsDateReader.ReadFrom(element);
        var type = Child(element, "type")?.Value ?? "Unknown";
        if (date?.Problem is not null)
        {
            problems.Add($"{type} event {GrampsId(element)}: the date \"{date.Text}\" was not used because {date.Problem}.");
        }

        var owner = $"Event {GrampsId(element)}";
        return new LifeEvent(GrampsId(element), type, date, IsPrivate(element))
        {
            Place = Child(element, "place") is { } reference ? FindPlace(reference, owner, date) : null,
            Description = TextOf(element, "description"),
            Attachments = ReadAttachments(element, owner),
        };
    }

    /// <summary>Reads notes, media, sources and citations, in the order they can refer to each other.</summary>
    private void ReadAttachableRecords()
    {
        foreach (var element in Records("notes", "note"))
        {
            notesByHandle[Handle(element)] = new Note(Handle(element), GrampsId(element), TextOf(element, "text") ?? "", IsPrivate(element))
            {
                LinksToPeople = ReadLinksToPeople(element),
            };
        }

        foreach (var element in Records("objects", "object"))
        {
            var file = Child(element, "file");
            mediaByHandle[Handle(element)] = new MediaItem(
                Handle(element),
                GrampsId(element),
                (string?)file?.Attribute("src") ?? "",
                TrimToNull((string?)file?.Attribute("description")));
        }

        foreach (var element in Records("sources", "source"))
        {
            sourcesByHandle[Handle(element)] = new Source(
                GrampsId(element),
                TextOf(element, "stitle"),
                TextOf(element, "sauthor"),
                TextOf(element, "spubinfo"),
                IsPrivate(element),
                ReadAttachments(element, $"Source {GrampsId(element)}"));
        }

        foreach (var element in Records("citations", "citation"))
        {
            var owner = $"Citation {GrampsId(element)}";
            if (Child(element, "sourceref") is { } reference && Find(reference, sourcesByHandle, owner, "source") is { } source)
            {
                citationsByHandle[Handle(element)] = new Citation(
                    GrampsId(element),
                    source,
                    TextOf(element, "page"),
                    GrampsDateReader.ReadFrom(element),
                    IsPrivate(element),
                    ReadAttachments(element, owner));
            }
        }
    }

    /// <summary>Gramps counts whole characters, so an emoji is one, and includes any space that is trimmed from the start of the text.</summary>
    private List<NoteLink> ReadLinksToPeople(XElement note)
    {
        const string addressOfPerson = "gramps://Person/handle/";
        var recorded = Child(note, "text")?.Value ?? "";
        var trimmedFromStart = recorded.Length - recorded.TrimStart().Length;
        var links = new List<NoteLink>();
        foreach (var style in Children(note, "style").Where(style => (string?)style.Attribute("name") == "link"))
        {
            if ((string?)style.Attribute("value") is not { } address || !address.StartsWith(addressOfPerson, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var range in Children(style, "range"))
            {
                if (FindPosition("start", range) is not { } start || FindPosition("end", range) is not { } end || start >= end)
                {
                    continue;
                }

                var words = recorded[start..end];
                var linked = words.Trim();
                if (linked.Length > 0)
                {
                    // Gramps puts an underscore before each handle in an export, but not in these addresses.
                    links.Add(new NoteLink(
                        start + words.Length - words.TrimStart().Length - trimmedFromStart,
                        linked.Length,
                        $"_{address[addressOfPerson.Length..]}"));
                }
            }
        }

        // Words can only lead to one place, so the first of any overlapping links is used.
        var separate = new List<NoteLink>();
        foreach (var link in links.OrderBy(link => link.Start))
        {
            if (separate.Count == 0 || separate[^1].Start + separate[^1].Length <= link.Start)
            {
                separate.Add(link);
            }
        }

        return separate;

        int? FindPosition(string attribute, XElement range)
        {
            if (!int.TryParse((string?)range.Attribute(attribute), NumberStyles.None, CultureInfo.InvariantCulture, out var characters))
            {
                return null;
            }

            var position = 0;
            for (; characters > 0 && position < recorded.Length; characters--)
            {
                position += char.IsSurrogatePair(recorded, position) ? 2 : 1;
            }

            return characters == 0 ? position : null;
        }
    }

    private void ReadPlaces()
    {
        var elementsByHandle = Records("places", "placeobj").ToDictionary(Handle);
        foreach (var handle in elementsByHandle.Keys)
        {
            ReadPlace(handle, []);
        }

        Place? ReadPlace(string handle, HashSet<string> placesInside)
        {
            if (placesByHandle.TryGetValue(handle, out var known))
            {
                return known.Latest;
            }

            // A place recorded as being inside itself is treated as having no larger place.
            if (!elementsByHandle.TryGetValue(handle, out var element) || !placesInside.Add(handle))
            {
                return null;
            }

            var names = Children(element, "pname").Select(name => (Value: ((string?)name.Attribute("value") ?? "").Trim(), Date: GrampsDateReader.ReadFrom(name))).ToList();
            if (names.Count == 0)
            {
                names.Add((TextOf(element, "ptitle") ?? "Unnamed place", null));
            }

            var enclosures = Children(element, "placeref").Select(reference => (Handle: (string?)reference.Attribute("hlink") ?? "", Date: GrampsDateReader.ReadFrom(reference))).ToList();
            var place = new Place(
                GrampsId(element),
                DatedPlace.Choose(names, day: null),
                IsPrivate(element),
                enclosures.Count == 0 ? null : ReadPlace(DatedPlace.Choose(enclosures, day: null), placesInside))
            {
                Type = (string?)element.Attribute("type"),
                Coordinates = Child(element, "coord") is { } position
                    ? Coordinates.Read((string?)position.Attribute("lat"), (string?)position.Attribute("long"))
                    : null,
                Attachments = ReadAttachments(element, $"Place {GrampsId(element)}"),
            };
            placesByHandle[handle] = new DatedPlace(place, names, enclosures);
            return place;
        }
    }

    /// <summary>The place as it was on the day of an event, with the larger places around it then.</summary>
    private Place? FindPlace(XElement reference, string owner, EventDate? date)
    {
        if (Find(reference, placesByHandle, owner, "place") is not { } found)
        {
            return null;
        }

        var day = date?.WrittenStart?.First ?? date?.Earliest ?? date?.Latest;
        return day is null ? found.Latest : FindOn(found, []);

        Place FindOn(DatedPlace place, HashSet<DatedPlace> placesInside)
        {
            placesInside.Add(place);
            var larger = place.Enclosures.Count > 0 && placesByHandle.TryGetValue(DatedPlace.Choose(place.Enclosures, day), out var enclosing) && !placesInside.Contains(enclosing)
                ? FindOn(enclosing, placesInside)
                : null;
            return place.Latest with { Name = DatedPlace.Choose(place.Names, day), EnclosedBy = larger, Latest = place.Latest };
        }
    }

    private Attachments ReadAttachments(XElement element, string owner) => new(
        Children(element, "objref").Where(reference => !IsPrivate(reference))
            .Select(reference => Find(reference, mediaByHandle, owner, "photo or file") is { } media ? media with { Crop = ReadCrop(reference) } : null)
            .OfType<MediaItem>().ToList(),
        Children(element, "noteref").Select(reference => Find(reference, notesByHandle, owner, "note")).OfType<Note>().ToList(),
        Children(element, "citationref").Select(reference => Find(reference, citationsByHandle, owner, "citation")).OfType<Citation>().ToList());

    /// <summary>Gramps records two opposite corners as percentages. A crop that is empty or covers the whole photo is ignored.</summary>
    private PhotoCrop? ReadCrop(XElement reference)
    {
        if (Child(reference, "region") is not { } region
            || ReadCorner("corner1_x") is not { } x1 || ReadCorner("corner1_y") is not { } y1
            || ReadCorner("corner2_x") is not { } x2 || ReadCorner("corner2_y") is not { } y2)
        {
            return null;
        }

        var crop = new PhotoCrop(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));
        return crop.Left == crop.Right || crop.Top == crop.Bottom || crop == new PhotoCrop(0, 0, 1, 1) ? null : crop;

        double? ReadCorner(string name) =>
            double.TryParse((string?)region.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var percentage) && double.IsFinite(percentage)
                ? Math.Clamp(percentage, 0, 100) / 100
                : null;
    }

    private Dictionary<string, LinkedRecord> ReadLinkedRecords()
    {
        // These lead to other people, or to details shared by the whole tree, so they do not show who a photo is about.
        string[] ignoredReferences = ["childref", "childof", "parentin", "personref", "tagref", "father", "mother", "place", "placeref", "reporef"];

        return root.Elements().Elements().Where(element => element.Attribute("handle") is not null).ToDictionary(Handle, record =>
        {
            var links = record.Descendants()
                .Where(element => element.Attribute("hlink") is not null && !ignoredReferences.Contains(element.Name.LocalName))
                .Select(element => new RecordLink(
                    (string)element.Attribute("hlink")!,
                    (string?)element.Ancestors(grampsNamespace + "childref").FirstOrDefault()?.Attribute("hlink"),
                    element.Parent == record,
                    IsPrivate(element)))
                .ToList();
            var kind = record.Name.LocalName switch
            {
                "person" => RecordKind.Person,
                "family" => RecordKind.Family,
                "event" => RecordKind.Event,
                "placeobj" => RecordKind.Place,
                "citation" => RecordKind.Citation,
                "source" => RecordKind.Source,
                "object" => RecordKind.Media,
                "note" => RecordKind.Note,
                _ => RecordKind.Other,
            };
            return new LinkedRecord(Handle(record), GrampsId(record), kind, IsPrivate(record), links);
        });
    }

    private Person ReadPerson(XElement element, Dictionary<string, string> tagNamesByHandle, Dictionary<string, LifeEvent> eventsByHandle)
    {
        var owner = $"Person {GrampsId(element)}";
        return new Person
        {
            GrampsId = GrampsId(element),
            Handle = Handle(element),
            DisplayName = ReadDisplayName(element, includePrivateNames: true) ?? "Unnamed person",
            PublicName = Children(element, "name").Any()
                ? ReadDisplayName(element, includePrivateNames: false)
                : "Unnamed person",
            PublicSurname = FindMainName(element, includePrivateNames: false) is { } publicName && ReadSurname(publicName) is { Length: > 0 } surname
                ? surname
                : null,
            OtherPublicNames = ReadOtherPublicNames(element),
            NamesInText = ReadNamesInText(element),
            Attachments = ReadAttachments(element, owner),
            Gender = Child(element, "gender")?.Value switch
            {
                "F" => Gender.Female,
                "M" => Gender.Male,
                "X" => Gender.Other,
                _ => Gender.Unknown,
            },
            IsPrivate = IsPrivate(element),
            TagNames = Children(element, "tagref")
                .Select(reference => Find(reference, tagNamesByHandle, owner, "tag"))
                .OfType<string>()
                .Distinct()
                .ToList(),
            OwnEvents = ReadEventReferences(element, eventsByHandle, owner, "Primary"),
        };
    }

    private Family ReadFamily(XElement element, Dictionary<string, Person> peopleByHandle, Dictionary<string, LifeEvent> eventsByHandle)
    {
        var familyId = GrampsId(element);
        var owner = $"Family {familyId}";
        var father = FindParent("father");
        var mother = FindParent("mother");
        var parentLinks = new List<ParentLink>();
        var children = new List<Person>();
        var privateChildren = new HashSet<Person>();

        foreach (var reference in Children(element, "childref"))
        {
            if (Find(reference, peopleByHandle, owner, "child") is not { } child)
            {
                continue;
            }

            children.Add(child);
            if (IsPrivate(reference))
            {
                privateChildren.Add(child);
            }

            AddLink(child, father, ParentRole.Father, "frel", reference);
            AddLink(child, mother, ParentRole.Mother, "mrel", reference);
        }

        return new Family
        {
            GrampsId = familyId,
            IsPrivate = IsPrivate(element),
            Father = father,
            Mother = mother,
            Events = ReadEventReferences(element, eventsByHandle, owner, "Family", "Primary"),
            ParentLinks = parentLinks,
            Children = children,
            PrivateChildren = privateChildren,
            Handle = Handle(element),
            Attachments = ReadAttachments(element, owner),
        };

        Person? FindParent(string elementName) =>
            Child(element, elementName) is { } reference ? Find(reference, peopleByHandle, owner, elementName) : null;

        void AddLink(Person child, Person? parent, ParentRole role, string relationshipAttribute, XElement reference)
        {
            if (parent is not null)
            {
                // Gramps leaves the relationship out when it is "Birth".
                var relationship = (string?)reference.Attribute(relationshipAttribute) ?? "Birth";
                parentLinks.Add(new ParentLink(child, parent, role, relationship, familyId) { IsPrivate = IsPrivate(reference) });
            }
        }
    }

    private List<LifeEvent> ReadEventReferences(XElement element, Dictionary<string, LifeEvent> eventsByHandle, string owner, params string[] acceptedRoles)
    {
        var events = new List<LifeEvent>();
        foreach (var reference in Children(element, "eventref"))
        {
            var role = (string?)reference.Attribute("role") ?? acceptedRoles[0];
            if (Find(reference, eventsByHandle, owner, "event") is not { } lifeEvent)
            {
                continue;
            }

            if (acceptedRoles.Contains(role))
            {
                events.Add(IsPrivate(reference) ? lifeEvent with { IsPrivate = true } : lifeEvent);
            }
            else
            {
                skippedEventLinks.Add(new SkippedEventLink(owner, lifeEvent, role));
            }
        }

        return events;
    }

    /// <summary>Returns the main name, or null if every name is private and those are not wanted.</summary>
    private string? ReadDisplayName(XElement person, bool includePrivateNames)
    {
        if (FindMainName(person, includePrivateNames) is not { } name)
        {
            return null;
        }

        return ReadFullName(name) is { Length: > 0 } fullName ? fullName : "Unnamed person";
    }

    private XElement? FindMainName(XElement person, bool includePrivateNames)
    {
        var names = Children(person, "name").Where(name => includePrivateNames || !IsPrivate(name)).ToList();
        return names.FirstOrDefault(candidate => (string?)candidate.Attribute("alt") != "1") ?? names.FirstOrDefault();
    }

    private string ReadFullName(XElement name)
    {
        var parts = new[] { TextOf(name, "first"), ReadSurname(name), TextOf(name, "suffix") };
        return string.Join(" ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private List<string> ReadOtherPublicNames(XElement person)
    {
        var mainName = FindMainName(person, includePrivateNames: false);
        var publicNames = Children(person, "name").Where(name => !IsPrivate(name)).ToList();
        return publicNames
            .Where(name => name != mainName)
            .Select(ReadFullName)
            .Concat(publicNames.SelectMany(name => new[] { TextOf(name, "call"), TextOf(name, "nick") }).OfType<string>())
            .Where(name => name.Length > 0 && name != (mainName is null ? null : ReadFullName(mainName)))
            .Distinct()
            .ToList();
    }

    private string ReadSurname(XElement name) => string.Join(" ", Children(name, "surname")
        .SelectMany(surname => new[] { (string?)surname.Attribute("prefix"), surname.Value, (string?)surname.Attribute("connector") })
        .Where(part => !string.IsNullOrWhiteSpace(part))
        .Select(part => part!.Trim()));

    /// <summary>Combines each given name, everyday name and nickname with each surname, in both orders.</summary>
    private List<string> ReadNamesInText(XElement person)
    {
        var names = Children(person, "name").ToList();
        var givenNames = names
            .SelectMany(name => new[] { TextOf(name, "first"), TextOf(name, "first")?.Split(' ')[0], TextOf(name, "call"), TextOf(name, "nick") })
            .OfType<string>()
            .Distinct()
            .ToList();
        var surnames = names
            .SelectMany(name => Children(name, "surname").Select(surname => surname.Value.Trim()).Append(ReadSurname(name)))
            .Where(surname => surname.Length > 0)
            .Distinct()
            .ToList();
        return givenNames
            .SelectMany(given => surnames.SelectMany(surname => new[] { $"{given} {surname}", $"{surname}, {given}", $"{surname} {given}" }))
            .Distinct()
            .ToList();
    }

    private TRecord? Find<TRecord>(XElement reference, Dictionary<string, TRecord> recordsByHandle, string owner, string kind)
        where TRecord : class
    {
        if (recordsByHandle.TryGetValue((string?)reference.Attribute("hlink") ?? "", out var record))
        {
            return record;
        }

        problems.Add($"{owner} refers to a {kind} that is not in the export.");
        return null;
    }

    private IEnumerable<XElement> Records(string groupName, string recordName) =>
        root.Elements(grampsNamespace + groupName).Elements(grampsNamespace + recordName);

    private IEnumerable<XElement> Children(XElement element, string name) => element.Elements(grampsNamespace + name);

    private XElement? Child(XElement element, string name) => element.Element(grampsNamespace + name);

    private string? TextOf(XElement element, string name) => TrimToNull(Child(element, name)?.Value);

    private static string? TrimToNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static string Handle(XElement element) =>
        (string?)element.Attribute("handle") ?? throw new UserFacingException($"A {element.Name.LocalName} in the export has no handle.");

    private static string GrampsId(XElement element) => (string?)element.Attribute("id") ?? "no ID";

    private static bool IsPrivate(XElement element) => (string?)element.Attribute("priv") == "1";
}
