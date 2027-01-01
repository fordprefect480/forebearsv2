using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>Shows a note's words, with links to the people and the web addresses in it.</summary>
public static class NoteText
{
    /// <param name="page">The page it is on. A name that would only link back to the same page stays as text.</param>
    public static Html Render(PublishedNote note, PageLink? page)
    {
        var parts = new List<Html>();
        var position = 0;
        foreach (var mention in note.People.Where(mention => mention.Person.Page.Path != page?.Path))
        {
            parts.Add(ExternalLinks.Render(note.Text[position..mention.Start]));
            parts.Add(PageParts.RenderPersonLink(mention.Person, words: note.Text.Substring(mention.Start, mention.Length)));
            position = mention.Start + mention.Length;
        }

        parts.Add(ExternalLinks.Render(note.Text[position..]));
        return Html.Join(parts);
    }

    /// <summary>Splits a long note where <see cref="NoteStart"/> says, without cutting the name of anyone it links to.</summary>
    public static (PublishedNote Start, PublishedNote Remainder) Split(PublishedNote note)
    {
        var length = NoteStart.Split(note.Text).Start.Length;
        if (note.People.FirstOrDefault(mention => mention.Start < length && length < mention.Start + mention.Length) is { } cut)
        {
            length = cut.Start + cut.Length;
        }

        return (note.Slice(0, length), note.Slice(length, note.Text.Length - length));
    }
}
