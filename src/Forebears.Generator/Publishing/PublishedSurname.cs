using System.Globalization;
using System.Text;

namespace Forebears.Generator.Publishing;

/// <summary>Everyone who shares a surname, and the page that lists them.</summary>
/// <param name="Name">Null for the people whose surname is not recorded.</param>
public sealed record PublishedSurname(string? Name, PageLink Page, IReadOnlyList<PersonLink> People)
{
    private static readonly StringComparer AlphabeticalOrder = StringComparer.Create(CultureInfo.GetCultureInfo("en"), ignoreCase: true);

    public BranchNumbers Branches { get; } = BranchNumbers.Combine(People.Select(person => person.Branches));

    /// <summary>The letter to list it under, without any accent. Names in other alphabets come under "Other".</summary>
    public string Letter => RemoveAccents(Name ?? "").FirstOrDefault(char.IsLetter) is var letter && char.IsAsciiLetter(letter)
        ? char.ToUpperInvariant(letter).ToString()
        : "Other";

    /// <param name="branchNumber">Null counts everyone.</param>
    public int CountPeople(int? branchNumber) =>
        branchNumber is null ? People.Count : People.Count(person => person.Branches.Contains(branchNumber.Value));

    /// <summary>Lists surnames alphabetically, then the people with none. People whose names are private are left out.</summary>
    public static IReadOnlyList<PublishedSurname> GroupPeople(IEnumerable<PublishedPerson> people)
    {
        var usedPaths = new HashSet<string>();
        return people
            .Where(person => person.HasPublicName)
            .GroupBy(person => person.Surname ?? "", StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key.Length == 0)
            .ThenBy(group => group.Key, AlphabeticalOrder)
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PublishedSurname(
                group.Key.Length == 0 ? null : group.Key,
                group.Key.Length == 0
                    ? new PageLink(CreatePath("surname-not-recorded"), "Surname not recorded")
                    : new PageLink(CreatePath(group.Key), group.Key),
                group.Select(person => person.Link).OrderBy(person => person.Name, AlphabeticalOrder).ToList()))
            .ToList();

        string CreatePath(string name)
        {
            var words = RemoveAccents(name).ToLowerInvariant()
                .Select(character => char.IsAsciiLetterOrDigit(character) ? character : ' ')
                .ToArray();
            var readableName = string.Join("-", new string(words).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            var baseName = readableName is "" or "index" ? "surname" : readableName;
            return Enumerable.Range(1, int.MaxValue)
                .Select(attempt => $"surnames/{baseName}{(attempt == 1 ? "" : $"-{attempt}")}.html")
                .First(usedPaths.Add);
        }
    }

    private static string RemoveAccents(string text) => new(text
        .Normalize(NormalizationForm.FormD)
        .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
        .ToArray());
}
