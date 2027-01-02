using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>A date that a page may show.</summary>
/// <param name="Words">For the middle of a sentence, such as "about 1927".</param>
/// <param name="Parts">Use this to decide anything, because the words are only for readers. Null if Gramps has only text, or another calendar.</param>
public sealed record PublishedDate(string Words, WrittenDate? Parts)
{
    /// <summary>For the start of a line, such as "About 1927".</summary>
    public string Capitalised => TextFormat.CapitaliseFirst(Words);

    /// <summary>For living people. Null if it cannot be given without a day or month, or there is no clear year.</summary>
    public static PublishedDate? OfYearOnly(EventDate? date)
    {
        if (date?.Written is not { HasYears: true } written)
        {
            return null;
        }

        var years = written.WithYearsOnly();

        // "After 14 March 1990" could still be in 1990, so "after 1990" would be wrong.
        var isInOr = years != written && (years.Form is DateForm.Before or DateForm.After);
        return new PublishedDate($"{(isInOr ? "in or " : "")}{DateWords.InFull(years)}", years);
    }
}
