namespace Forebears.Generator.Model;

/// <param name="IsPrivate">True if either the event or the person's or family's link to it is private.</param>
public sealed record LifeEvent(string GrampsId, string Type, EventDate? Date, bool IsPrivate)
{
    public Place? Place { get; init; }

    public string? Description { get; init; }

    public Attachments Attachments { get; init; } = Attachments.None;

    public bool IsBirth => Type == "Birth";

    public bool ProvesDeath => IsProbate || Type is "Death" or "Burial" or "Cremation";

    public bool IsProbate => Type == "Probate";
}
