using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Spots text that names a living or private person. It ignores capitals, accents and punctuation, but it
/// cannot recognise a first name on its own, or a spelling that is not in Gramps.
/// Families reuse names, so a match does not count if it is only part of the longer name of someone who can be shown:
/// "Owen Moss" within "Owen James Moss". If the names are equally long, it could be either person, so it counts.
/// </summary>
public sealed class HiddenNameDetector
{
    private readonly ILookup<string, (string[] Words, Person Person)> namesByFirstWord;

    private readonly ILookup<string, string[]> shownNamesByFirstWord;

    /// <param name="shownPeople">People who have died and are not private.</param>
    public HiddenNameDetector(IEnumerable<Person> hiddenPeople, IEnumerable<Person> shownPeople)
    {
        namesByFirstWord = FindNames(hiddenPeople).ToLookup(name => name.Words[0]);
        shownNamesByFirstWord = FindNames(shownPeople).ToLookup(name => name.Words[0], name => name.Words);
    }

    private static IEnumerable<(string[] Words, Person Person)> FindNames(IEnumerable<Person> people) => people
        .SelectMany(person => person.NamesInText.Append(person.DisplayName).Select(name => (Words: SplitIntoWords(name), Person: person)))
        .Where(name => name.Words.Length > 1);

    public Person? FindIn(string text)
    {
        var words = SplitIntoWords(text);
        for (var index = 0; index < words.Length; index++)
        {
            var remainingWords = words.AsSpan(index);
            foreach (var (nameWords, person) in namesByFirstWord[words[index]])
            {
                if (remainingWords.StartsWith(nameWords) && !IsPartOfShownName(words, index, nameWords.Length))
                {
                    return person;
                }
            }
        }

        return null;
    }

    private bool IsPartOfShownName(string[] words, int start, int length) =>
        Enumerable.Range(0, start + 1).Any(shownStart => shownNamesByFirstWord[words[shownStart]].Any(shownName =>
            shownName.Length > length
            && shownStart + shownName.Length >= start + length
            && words.AsSpan(shownStart).StartsWith(shownName)));

    private static string[] SplitIntoWords(string text)
    {
        // "Frank's" becomes "frank s", so possessives still match.
        var simplified = TextFormat.RemoveAccents(text)
            .Select(character => char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ')
            .ToArray();
        return new string(simplified).Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
