namespace Forebears.Generator.Model;

/// <summary>Photos, notes and sources attached to a record. Private links to them are already left out.</summary>
public sealed record Attachments(IReadOnlyList<MediaItem> Media, IReadOnlyList<Note> Notes, IReadOnlyList<Citation> Citations)
{
    public static readonly Attachments None = new([], [], []);
}

/// <param name="Path">The path recorded in Gramps, which may be from another computer.</param>
public sealed record MediaItem(string Handle, string GrampsId, string Path, string MimeType, string? Description)
{
    /// <summary>
    /// The part of the photo chosen for the record it is attached to, such as one face in a group. The same photo can
    /// have another crop elsewhere. Null means the whole photo.
    /// </summary>
    public PhotoCrop? Crop { get; init; }
}

/// <summary>Part of a photo that is the right way up. Each side is a fraction of its width or height, from the top left.</summary>
public sealed record PhotoCrop(double Left, double Top, double Right, double Bottom);

public sealed record Note(string Handle, string GrampsId, string Text, bool IsPrivate)
{
    /// <summary>The words the owner linked to people in Gramps. Links to anything else are left out.</summary>
    public IReadOnlyList<NoteLink> LinksToPeople { get; init; } = [];
}

/// <param name="Start">Where the linked words start in the note's text.</param>
public sealed record NoteLink(int Start, int Length, string PersonHandle);

public sealed record Source(string GrampsId, string? Title, string? Author, string? PublicationDetails, bool IsPrivate, Attachments Attachments);

/// <param name="Page">Where in the source the information is, in the owner's words.</param>
public sealed record Citation(string GrampsId, Source Source, string? Page, EventDate? Date, bool IsPrivate, Attachments Attachments);
