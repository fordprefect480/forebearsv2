namespace Forebears.Generator.Model;

/// <param name="IsPrivate">True if either the event or the person's or family's link to it is private.</param>
public sealed record LifeEvent(string GrampsId, string Type, EventDate? Date, bool IsPrivate)
{
    public Place? Place { get; init; }

    public string? Description { get; init; }

    public Attachments Attachments { get; init; } = Attachments.None;

    public bool IsBirth => Type == "Birth";

    /// <summary>
    /// Whether its date says something personal about everyone in it, such as when they were born or married.
    /// It matches parts of the name, because Gramps users can add types of their own.
    /// </summary>
    public bool IsBirthOrMarriage => BirthAndMarriageWords.Any(word => Type.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static readonly string[] BirthAndMarriageWords =
        ["Birth", "Baptism", "Christening", "Adopt", "Engagement", "Marriage", "Wedding", "Divorce", "Annulment"];

    public bool ProvesDeath => IsProbate || Type is "Death" or "Burial" or "Cremation";

    public bool IsProbate => Type == "Probate";
}
