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
    public string Handle { get; init; } = "";

    public required string GrampsId { get; init; }

    public required string DisplayName { get; init; }

    /// <summary>The first name that is not private, or null if every name is private.</summary>
    public string? PublicName { get; init; }

    /// <summary>The surname in the public name, with any prefix such as "van". Null if there is none.</summary>
    public string? PublicSurname { get; init; }

    /// <summary>Nicknames and other names that are not private, such as a married name. Used only for search.</summary>
    public IReadOnlyList<string> OtherPublicNames { get; init; } = [];

    /// <summary>Every form of name the person might be called by in text, such as nicknames and married names.</summary>
    public IReadOnlyList<string> NamesInText { get; init; } = [];

    public required Gender Gender { get; init; }

    public required bool IsPrivate { get; init; }

    public required IReadOnlyList<string> TagNames { get; init; }

    /// <summary>Events in which this person is the main participant, not a witness or other guest.</summary>
    public required IReadOnlyList<LifeEvent> OwnEvents { get; init; }

    public Attachments Attachments { get; init; } = Attachments.None;

    public override string ToString() => $"{DisplayName} ({GrampsId})";
}
