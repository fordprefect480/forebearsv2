using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>When someone was born and died, as shown beside their name.</summary>
/// <param name="Birth">Null if it is not known.</param>
/// <param name="Death">Null if it is not known. Only people who have died have life dates at all.</param>
public sealed record LifeDates(PublishedDate? Birth, PublishedDate? Death)
{
    private const string NotKnown = "Dates not known";

    /// <summary>Whether naming both dates would only repeat the same words.</summary>
    private bool AreSame => Birth?.Words == Death?.Words;

    public bool AreKnown => Birth is not null || Death is not null;

    /// <summary>Such as "2 March 1901 – 1970" or "Born 1881 to 1900 (est.), died 1950".</summary>
    public string InFull => string.Join(" ", InFullByLine);

    /// <summary>The same as <see cref="InFull"/>, with the birth and the death apart if they can go on two lines.</summary>
    public IReadOnlyList<string> InFullByLine => Describe(Birth, Death, AreSame);

    /// <summary>Only the years. Any doubt stays, as in "About 1841 – 1900".</summary>
    public string InYears => string.Join(" ", Describe(KeepYears(Birth), KeepYears(Death), AreSame));

    /// <summary>The same as <see cref="InYears"/> in the fewest letters, such as "c. 1841 – 1900".</summary>
    public string InFewLetters
    {
        get
        {
            var (birth, death) = (KeepYears(Birth), KeepYears(Death));
            return (birth, death) switch
            {
                (null, null) => NotKnown,
                (not null, null) => $"Born {Shorten(birth)}",
                (null, not null) => $"Died {Shorten(death)}",
                _ when AreSame => $"Born and died {Shorten(birth)}",

                // Beside a range of years, a second dash would be unclear.
                _ when NeedsWord(birth) || NeedsWord(death) => IsRange(birth) || IsRange(death)
                    ? $"{Shorten(birth)} to {Shorten(death)}"
                    : JoinLifespan(Shorten(birth), Shorten(death), ArePlainYears(birth, death)),
                _ => JoinLifespan(IsAbout(birth) ? Shorten(birth) : birth.Capitalised, IsAbout(death) ? Shorten(death) : death.Words, ArePlainYears(birth, death)),
            };
        }
    }

    private static IReadOnlyList<string> Describe(PublishedDate? birth, PublishedDate? death, bool areSame) => (birth, death) switch
    {
        (null, null) => [NotKnown],
        (not null, null) => [$"Born {AfterWord(birth)}"],
        (null, not null) => [$"Died {AfterWord(death)}"],
        _ when areSame => [$"Born and died {AfterWord(birth)}"],
        _ when NeedsWord(birth) || NeedsWord(death) => [$"Born {AfterWord(birth)},", $"died {AfterWord(death)}"],
        _ when ArePlainYears(birth, death) => [JoinLifespan(birth.Words, death.Words, arePlainYears: true)],

        // An estimate such as "1892 to 1896" has words, so that it does not look like a lifespan.
        _ => [$"{birth.Capitalised} –", death.Words],
    };

    /// <summary>The dash has spaces if either side is more than a year.</summary>
    private static string JoinLifespan(string birth, string death, bool arePlainYears) => arePlainYears ? $"{birth}–{death}" : $"{birth} – {death}";

    private static bool ArePlainYears(PublishedDate birth, PublishedDate death) => birth.Parts?.IsPlainYear == true && death.Parts?.IsPlainYear == true;

    private static bool NeedsWord(PublishedDate date) => date.Parts is { } parts && DateWords.NeedsBornOrDied(parts);

    private static bool IsRange(PublishedDate date) => date.Parts?.Last is not null;

    private static bool IsAbout(PublishedDate date) => date.Parts?.Form == DateForm.About;

    private static string AfterWord(PublishedDate date) => date.Parts is { } parts ? DateWords.AfterBornOrDied(parts) : date.Words;

    private static string Shorten(PublishedDate date) => date.Parts is { } parts ? DateWords.InFewLetters(parts) : date.Words;

    /// <summary>A date whose year is not known has nothing left. One that is only text stays as it is.</summary>
    private static PublishedDate? KeepYears(PublishedDate? date) =>
        date?.Parts is not { } parts ? date
        : parts.HasYears ? new PublishedDate(DateWords.InFull(parts.WithYearsOnly()), parts.WithYearsOnly())
        : null;
}
