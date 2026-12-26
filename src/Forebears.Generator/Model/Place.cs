namespace Forebears.Generator.Model;

/// <param name="EnclosedBy">The larger place this one is in, such as a town's state.</param>
public sealed record Place(string GrampsId, string Name, bool IsPrivate, Place? EnclosedBy)
{
    public Attachments Attachments { get; init; } = Attachments.None;
}
