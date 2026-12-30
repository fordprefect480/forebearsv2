using System.Text.RegularExpressions;

namespace Forebears.Generator.Site;

/// <summary>Finds a good place to pause a long note: the end of a sentence if there is one nearby, or else between words.</summary>
public static partial class NoteStart
{
    private const int Shortest = 80;
    private const int Longest = 160;

    /// <returns>Two parts that make the whole note again when joined.</returns>
    public static (string Start, string Remainder) Split(string note)
    {
        if (note.Length <= Longest)
        {
            return (note, "");
        }

        var beginning = note[..(Longest + 1)];
        var length = SentenceEnd().Matches(beginning).Select(match => match.Index).LastOrDefault(index => index >= Shortest);
        if (length == 0)
        {
            var lastSpace = beginning.AsSpan().LastIndexOfAny(" \t\r\n");
            length = lastSpace >= Shortest ? lastSpace : Longest;
        }

        // Never cut an address, which would break its link. It is kept whole, on whichever side leaves something to read.
        var address = ExternalLinks.FindAddresses(note).FirstOrDefault(found => found.Start < length && length < found.Start + found.Length);
        if (address.Length > 0)
        {
            length = string.IsNullOrWhiteSpace(note[..address.Start]) ? address.Start + address.Length : address.Start;
            return (note[..length], note[length..]);
        }

        // Never cut a character, such as an emoji, that is stored as two.
        length -= char.IsHighSurrogate(note[length - 1]) ? 1 : 0;
        return (note[..length], note[length..]);
    }

    /// <summary>A capital must follow, so that "no. 12" is not taken for the end of a sentence. A line break also counts.</summary>
    [GeneratedRegex(@"(?<=[.!?][""'”’)]?)(?=\s+[""'“‘(]?\p{Lu})|(?<=\S)(?=[ \t]*\r?\n)")]
    private static partial Regex SentenceEnd();
}
