namespace Forebears.Generator.Model;

/// <param name="EnclosedBy">The larger place this one is in, such as a town's state.</param>
public sealed record Place(string GrampsId, string Name, bool IsPrivate, Place? EnclosedBy)
{
    /// <summary>The kind of place in Gramps, such as "Town" or "Building".</summary>
    public string? Type { get; init; }

    public Attachments Attachments { get; init; } = Attachments.None;
}
