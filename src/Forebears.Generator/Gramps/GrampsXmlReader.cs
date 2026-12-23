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

        return new LifeEvent(GrampsId(element), type, date, IsPrivate(element));
    }

    private Person ReadPerson(XElement element, Dictionary<string, string> tagNamesByHandle, Dictionary<string, LifeEvent> eventsByHandle)
    {
        var owner = $"Person {GrampsId(element)}";
        return new Person
        {
            GrampsId = GrampsId(element),
            DisplayName = ReadDisplayName(element),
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

        foreach (var reference in Children(element, "childref"))
        {
            if (Find(reference, peopleByHandle, owner, "child") is not { } child)
            {
                continue;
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
        };

        Person? FindParent(string elementName) =>
            Child(element, elementName) is { } reference ? Find(reference, peopleByHandle, owner, elementName) : null;

        void AddLink(Person child, Person? parent, ParentRole role, string relationshipAttribute, XElement reference)
        {
            if (parent is not null)
            {
                // Gramps leaves the relationship out when it is "Birth".
                var relationship = (string?)reference.Attribute(relationshipAttribute) ?? "Birth";
                parentLinks.Add(new ParentLink(child, parent, role, relationship, familyId));
            }
        }
    }

    private List<LifeEvent> ReadEventReferences(XElement element, Dictionary<string, LifeEvent> eventsByHandle, string owner, params string[] acceptedRoles)
    {
        var events = new List<LifeEvent>();
        foreach (var reference in Children(element, "eventref"))
        {
            var role = (string?)reference.Attribute("role") ?? acceptedRoles[0];
            if (Find(reference, eventsByHandle, owner, "event") is { } lifeEvent && acceptedRoles.Contains(role))
            {
                events.Add(IsPrivate(reference) ? lifeEvent with { IsPrivate = true } : lifeEvent);
            }
        }

        return events;
    }

    private string ReadDisplayName(XElement person)
    {
        var names = Children(person, "name").ToList();
        var name = names.FirstOrDefault(candidate => (string?)candidate.Attribute("alt") != "1") ?? names.FirstOrDefault();
        if (name is null)
        {
            return "Unnamed person";
        }

        var surnames = Children(name, "surname").SelectMany(surname => new[]
        {
            (string?)surname.Attribute("prefix"),
            surname.Value,
            (string?)surname.Attribute("connector"),
        });
        var parts = surnames.Prepend(Child(name, "first")?.Value).Append(Child(name, "suffix")?.Value);
        var fullName = string.Join(" ", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));
        return fullName.Length == 0 ? "Unnamed person" : fullName;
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

    private static string Handle(XElement element) =>
        (string?)element.Attribute("handle") ?? throw new UserFacingException($"A {element.Name.LocalName} in the export has no handle.");

    private static string GrampsId(XElement element) => (string?)element.Attribute("id") ?? "no ID";

    private static bool IsPrivate(XElement element) => (string?)element.Attribute("priv") == "1";
}
