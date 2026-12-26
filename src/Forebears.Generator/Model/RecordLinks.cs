namespace Forebears.Generator.Model;

public enum RecordKind
{
    Person,
    Family,
    Event,
    Place,
    Citation,
    Source,
    Media,
    Note,
    Other,
}

/// <summary>
/// A record and everything it refers to, however deeply nested. Privacy checks use this instead of the
/// other models, so a photo attached somewhere the site does not show still counts as linked.
/// </summary>
public sealed record LinkedRecord(string Handle, string GrampsId, RecordKind Kind, bool IsPrivate, IReadOnlyList<RecordLink> Links);

/// <param name="ChildHandle">For links inside a family's entry for one child, that child. Otherwise null.</param>
/// <param name="IsDirect">True if the link is on the record itself, not inside something like an attribute.</param>
/// <param name="IsPrivate">True if the link itself is private, whatever the records at each end.</param>
public sealed record RecordLink(string TargetHandle, string? ChildHandle, bool IsDirect, bool IsPrivate);
