namespace Forebears.Generator.Model;

/// <summary>Photos, notes and sources attached to a record. Private links to them are already left out.</summary>
public sealed record Attachments(IReadOnlyList<MediaItem> Media, IReadOnlyList<Note> Notes, IReadOnlyList<Citation> Citations)
{
    public static readonly Attachments None = new([], [], []);
}

/// <param name="Path">The path recorded in Gramps, which may be from another computer.</param>
public sealed record MediaItem(string Handle, string GrampsId, string Path, string MimeType, string? Description);

public sealed record Note(string Handle, string GrampsId, string Text, bool IsPrivate);

public sealed record Source(string GrampsId, string? Title, string? Author, string? PublicationDetails, bool IsPrivate, Attachments Attachments);

/// <param name="Page">Where in the source the information is, in the owner's words.</param>
public sealed record Citation(string GrampsId, Source Source, string? Page, EventDate? Date, bool IsPrivate, Attachments Attachments);
