namespace Forebears.Generator.Model;

/// <summary>
/// Everything milestone 1 needs from the Gramps export, including private records.
/// It must stay in memory: privacy rules have to run before anything is published from it.
/// </summary>
public sealed record FamilyTree
{
    public required IReadOnlyList<Person> People { get; init; }

    public required IReadOnlyList<Family> Families { get; init; }

    public required int EventCount { get; init; }

    public required IReadOnlySet<string> TagNames { get; init; }

    /// <summary>Unreadable dates, broken references and similar problems found while reading.</summary>
    public required IReadOnlyList<string> Problems { get; init; }

    public IEnumerable<ParentLink> ParentLinks => Families.SelectMany(family => family.ParentLinks);
}
