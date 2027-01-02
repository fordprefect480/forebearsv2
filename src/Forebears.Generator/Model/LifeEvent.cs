namespace Forebears.Generator.Model;

/// <param name="Type">The type as Gramps names it, which may be one that a user added. Use <see cref="LifeEvent.Kind"/> to decide anything from it.</param>
/// <param name="IsPrivate">True if either the event or the person's or family's link to it is private.</param>
public sealed record LifeEvent(string GrampsId, string Type, EventDate? Date, bool IsPrivate)
{
    public EventKind Kind { get; } = EventKinds.Find(Type);

    public Place? Place { get; init; }

    public string? Description { get; init; }

    public Attachments Attachments { get; init; } = Attachments.None;

    /// <summary>
    /// Whether its date says something personal about everyone in it, such as when they were born or married.
    /// It matches parts of the name, because Gramps users can add types of their own.
    /// </summary>
    public bool IsBirthOrMarriage => BirthAndMarriageWords.Any(word => Type.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static readonly string[] BirthAndMarriageWords =
        ["Birth", "Baptism", "Christening", "Adopt", "Engagement", "Marriage", "Wedding", "Divorce", "Annulment"];

    public bool ProvesDeath => IsProbate || Kind is EventKind.Death or EventKind.Burial or EventKind.Cremation;

    public bool IsProbate => Kind == EventKind.Probate;
}
