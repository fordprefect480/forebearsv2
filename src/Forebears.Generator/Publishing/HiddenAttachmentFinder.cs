using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Finds every photo, scan and note linked to a living person or a private record, however indirectly.
/// For example, a census page is hidden if any citation of it is used for someone living.
/// </summary>
public static class HiddenAttachmentFinder
{
    /// <returns>The handle of each hidden photo, scan or note, with the reason it is hidden.</returns>
    public static IReadOnlyDictionary<string, string> Find(FamilyTree tree, IReadOnlySet<Person> livingPeople)
    {
        var reasonsByHandle = new Dictionary<string, string>();
        var visited = new HashSet<string>();
        var hiddenPeople = livingPeople.Concat(tree.People.Where(person => person.IsPrivate)).ToHashSet();
        var hiddenPeopleByHandle = hiddenPeople.ToDictionary(person => person.Handle);

        foreach (var record in tree.RecordsByHandle.Values.Where(record => record.IsPrivate))
        {
            Hide(record.Handle, $"linked to the private {record.Kind.ToString().ToLowerInvariant()} {record.GrampsId}");
        }

        foreach (var person in hiddenPeople)
        {
            Hide(person.Handle, ReasonFor(person));
        }

        HideEventsWithPrivateLinks();

        foreach (var family in tree.Families)
        {
            var hiddenPartner = family.Partners.FirstOrDefault(hiddenPeople.Contains);
            var hiddenMember = hiddenPartner ?? family.Children.FirstOrDefault(hiddenPeople.Contains);
            foreach (var link in tree.RecordsByHandle.TryGetValue(family.Handle, out var record) ? record.Links : [])
            {
                var isFamilyPhoto = link.IsDirect && KindOf(link.TargetHandle) == RecordKind.Media;
                var hiddenPerson = link.ChildHandle is not null
                    ? hiddenPeopleByHandle.GetValueOrDefault(link.ChildHandle)
                    : isFamilyPhoto ? hiddenMember : hiddenPartner;
                if (hiddenPerson is not null)
                {
                    Hide(link.TargetHandle, ReasonFor(hiddenPerson));
                }
            }
        }

        return reasonsByHandle;

        // The others at a shared event keep it on their pages, but its notes and scans could name whoever's link is private.
        void HideEventsWithPrivateLinks()
        {
            var linksByEvent = tree.RecordsByHandle.Values
                .Where(record => record.Kind == RecordKind.Person)
                .SelectMany(person => person.Links.Where(link => KindOf(link.TargetHandle) == RecordKind.Event).Select(link => (Person: person, Link: link)))
                .GroupBy(entry => entry.Link.TargetHandle);
            foreach (var links in linksByEvent.Where(links => links.Select(entry => entry.Person.Handle).Distinct().Count() > 1))
            {
                if (links.FirstOrDefault(entry => entry.Link.IsPrivate).Person is { } person)
                {
                    Hide(links.Key, $"linked to a shared event, and {person.GrampsId}'s link to that event is private");
                }
            }
        }

        RecordKind? KindOf(string handle) => tree.RecordsByHandle.GetValueOrDefault(handle)?.Kind;

        string ReasonFor(Person person) => $"linked to {person}, who is {(livingPeople.Contains(person) ? "treated as living" : "private")}";

        void Hide(string startingHandle, string reason)
        {
            var toVisit = new Stack<string>([startingHandle]);
            while (toVisit.TryPop(out var handle))
            {
                if (!visited.Add(handle) || !tree.RecordsByHandle.TryGetValue(handle, out var record))
                {
                    continue;
                }

                if (record.Kind is RecordKind.Media or RecordKind.Note)
                {
                    reasonsByHandle[handle] = reason;
                    continue;
                }

                foreach (var link in record.Links)
                {
                    if (KindOf(link.TargetHandle) is RecordKind.Event or RecordKind.Citation or RecordKind.Source or RecordKind.Media or RecordKind.Note)
                    {
                        toVisit.Push(link.TargetHandle);
                    }
                }
            }
        }
    }
}
