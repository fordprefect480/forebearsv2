namespace Forebears.Generator.Model;

/// <summary>
/// A place as it was on one day. Its name and the larger place around it can change, so two events at the same place may have
/// different ones. <see cref="Latest"/> is the same for both.
/// </summary>
/// <param name="EnclosedBy">The larger place this one is in, such as a town's state.</param>
public sealed record Place(string GrampsId, string Name, bool IsPrivate, Place? EnclosedBy)
{
    /// <summary>The kind of place in Gramps, such as "Town" or "Building".</summary>
    public string? Type { get; init; }

    /// <summary>Null if Gramps has none, or they cannot be read.</summary>
    public Coordinates? Coordinates { get; init; }

    /// <summary>The place as it was most recently, for its own page.</summary>
    public Place Latest
    {
        get => field ?? this;
        init;
    }

    public Attachments Attachments { get; init; } = Attachments.None;
}
