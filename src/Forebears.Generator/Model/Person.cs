namespace Forebears.Generator.Model;

public enum Gender
{
    Unknown,
    Female,
    Male,
    Other,
}

/// <summary>A person. Two people are equal only if they are the same record.</summary>
public sealed class Person
{
    public required string GrampsId { get; init; }

    public required string DisplayName { get; init; }

    public required Gender Gender { get; init; }

    public required bool IsPrivate { get; init; }

    public required IReadOnlyList<string> TagNames { get; init; }

    /// <summary>Events in which this person is the main participant, not a witness or other guest.</summary>
    public required IReadOnlyList<LifeEvent> OwnEvents { get; init; }

    public override string ToString() => $"{DisplayName} ({GrampsId})";
}
