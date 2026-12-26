using System.Globalization;
using System.Text;
using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Spots text that names a living or private person. It ignores capitals, accents and punctuation, but it
/// cannot recognise a first name on its own, or a spelling that is not in Gramps.
/// </summary>
public sealed class HiddenNameDetector
{
    private readonly ILookup<string, (string[] Words, Person Person)> namesByFirstWord;

    public HiddenNameDetector(IEnumerable<Person> hiddenPeople)
    {
        namesByFirstWord = hiddenPeople
            .SelectMany(person => person.NamesInText.Append(person.DisplayName).Select(name => (Words: SplitIntoWords(name), Person: person)))
            .Where(name => name.Words.Length > 1)
            .ToLookup(name => name.Words[0]);
    }

    public Person? FindIn(string text)
    {
        var words = SplitIntoWords(text);
        for (var index = 0; index < words.Length; index++)
        {
            var remainingWords = words.AsSpan(index);
            foreach (var (nameWords, person) in namesByFirstWord[words[index]])
            {
                if (remainingWords.StartsWith(nameWords))
                {
                    return person;
                }
            }
        }

        return null;
    }

    private static string[] SplitIntoWords(string text)
    {
        // "Frank's" becomes "frank s", so possessives still match.
        var simplified = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                simplified.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ');
            }
        }

        return simplified.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
