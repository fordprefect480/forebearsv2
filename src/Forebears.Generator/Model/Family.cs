namespace Forebears.Generator.Model;

/// <summary>A couple or single parent, with their children. Gramps' "father" and "mother" are positions, not genders.</summary>
public sealed class Family
{
    public required string GrampsId { get; init; }

    public required bool IsPrivate { get; init; }

    public required Person? Father { get; init; }

    public required Person? Mother { get; init; }

    public required IReadOnlyList<LifeEvent> Events { get; init; }

    public required IReadOnlyList<ParentLink> ParentLinks { get; init; }

    public IEnumerable<Person> Partners => new[] { Father, Mother }.OfType<Person>();
}
