namespace Forebears.Generator.Publishing;

/// <param name="People">The words that link to someone's page, in order. They never overlap.</param>
public sealed record PublishedNote(string Text, IReadOnlyList<PersonMention> People)
{
    /// <summary>Part of the note, with the links that are in it.</summary>
    public PublishedNote Slice(int start, int length) => new(
        Text.Substring(start, length),
        People
            .Where(mention => mention.Start >= start && mention.Start + mention.Length <= start + length)
            .Select(mention => mention with { Start = mention.Start - start })
            .ToList());
}

/// <summary>Words in a note that the owner linked to someone in Gramps, such as "Aunty Amy".</summary>
public sealed record PersonMention(int Start, int Length, PersonLink Person);
