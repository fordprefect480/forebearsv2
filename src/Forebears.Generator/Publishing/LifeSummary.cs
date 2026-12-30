using System.Text.RegularExpressions;
using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// A sentence or two that introduces someone, such as "Furniture maker. Born in Wattle Creek, one of 16 children.
/// Married Beatrice Birch in 1927 and died aged 69." It repeats only what their page already shows, and leaves out
/// anything the records do not say. The sentences have no subject, so they never need a pronoun.
/// </summary>
public static partial class LifeSummary
{
    private const int LongestOccupation = 45;
    private const int FewestChildrenToMention = 3;
    private const int MostMarriagesToName = 2;

    /// <summary>What census takers and others wrote in place of an occupation.</summary>
    private static readonly HashSet<string> NotOccupations = new(
        ["Widow", "Widower", "Married", "Unmarried", "Single", "Spinster", "Bachelor", "Scholar", "Student", "Pupil", "Retired", "None", "Nil", "Unknown", "Unemployed", "No work"],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns null if there is nothing to say.</summary>
    /// <param name="person">Someone treated as having died, with their events.</param>
    /// <param name="gender">As recorded in Gramps, for "son" or "daughter".</param>
    /// <param name="birthplace">The town or larger place, such as "Wattle Creek, New South Wales".</param>
    /// <param name="arrival">The country they moved to, if it was not the one they were born in, and the event.</param>
    public static string? Describe(PublishedPerson person, Gender gender, string? birthplace, (string Country, PublishedEvent Event)? arrival)
    {
        // "Married Edith in 1911, had 19 children" would say that all of them were hers.
        var spouses = FindMarriages(person.Events).Select(marriage => marriage.Partner!.GrampsId).ToHashSet();
        var isWithMarriages = spouses.Count == 0 || person.Couples.Where(couple => couple.Children.Count > 0).All(couple => couple.Partner is { } partner && spouses.Contains(partner.GrampsId));
        var sentences = new[]
        {
            FindOccupation(person.Events),
            DescribeBirth(person, gender, birthplace),
            isWithMarriages ? null : DescribeChildren(person),
            DescribeLife(person, isWithMarriages, arrival),
        }.OfType<string>().Select(sentence => $"{TextFormat.CapitaliseFirst(sentence).TrimEnd('.')}.").ToList();
        return sentences.Count == 0 ? null : string.Join(" ", sentences);
    }

    /// <summary>The occupation recorded most often, then the one held for longest, then the first.</summary>
    private static string? FindOccupation(IEnumerable<PublishedEvent> events) => events
        .Where(lifeEvent => lifeEvent is { Title: "Occupation", Partner: null, Child: null, Description: not null })
        .Select(lifeEvent => (Text: lifeEvent.Description!.Trim(), Days: lifeEvent.End?.Last.DayNumber - lifeEvent.Start?.First.DayNumber ?? 0))
        .Where(entry => entry.Text.Length is > 0 and <= LongestOccupation && !NotOccupations.Contains(entry.Text) && !Doubt().IsMatch(entry.Text))
        .GroupBy(entry => entry.Text, StringComparer.OrdinalIgnoreCase)
        .OrderByDescending(group => group.Count())
        .ThenByDescending(group => group.Sum(entry => entry.Days))
        .FirstOrDefault()?.Key;

    private static string? DescribeBirth(PublishedPerson person, Gender gender, string? birthplace)
    {
        var childCount = person.Siblings.Count(sibling => sibling.Relationship is null) + 1;
        var family = person.Parents.Count > 0 && childCount >= FewestChildrenToMention ? $"one of {childCount} children" : DescribeParents(person, gender);

        // Some births have a place such as "At Sea".
        var birth = birthplace is null ? null
            : birthplace.StartsWith("At ", StringComparison.OrdinalIgnoreCase) ? $"born {birthplace.ToLowerInvariant()}"
            : $"born in {birthplace}";
        return birth is null ? family : family is null ? birth : $"{birth}, {family}";
    }

    /// <summary>Returns, for example, "daughter of William Ashford and Edith Moss". Null unless every parent shown is a birth parent with a name.</summary>
    private static string? DescribeParents(PublishedPerson person, Gender gender)
    {
        if (person.Parents.Count is 0 or > 2 || person.Parents.Any(parent => parent.Relationship is not null || parent.Name == PublishedSite.NameWithheld))
        {
            return null;
        }

        var child = gender switch
        {
            Gender.Male => "son",
            Gender.Female => "daughter",
            _ => "child",
        };
        return $"{child} of {string.Join(" and ", person.Parents.Select(parent => parent.Name))}";
    }

    /// <summary>Counts the children on the page, apart from stepchildren and others with a different relationship.</summary>
    private static string? DescribeChildren(PublishedPerson person) =>
        person.Couples.SelectMany(couple => couple.Children).Where(child => child.Relationship is null).DistinctBy(child => child.GrampsId).Count() switch
        {
            0 => null,
            1 => "had a child",
            var count => $"had {count} children",
        };

    private static string? DescribeLife(PublishedPerson person, bool includesChildren, (string Country, PublishedEvent Event)? arrival)
    {
        var clauses = new[]
        {
            arrival is { } move ? $"came to {AddWhen(move.Country, move.Event)}" : null,
            DescribeMarriages(person.Events),
            includesChildren ? DescribeChildren(person) : null,
            DescribeDeath(person.Events),
        }.OfType<string>().ToList();
        return clauses.Count == 0 ? null
            : clauses.Count == 1 ? clauses[0]
            : $"{string.Join(", ", clauses.SkipLast(1))}{(clauses.Count > 2 || clauses[0].Contains(',') ? "," : "")} and {clauses[^1]}";
    }

    private static List<PublishedEvent> FindMarriages(IEnumerable<PublishedEvent> events) => events
        .Where(lifeEvent => lifeEvent is { Title: "Marriage", Partner: not null, Child: null })
        .DistinctBy(lifeEvent => lifeEvent.Partner!.GrampsId)
        .ToList();

    private static string? DescribeMarriages(IEnumerable<PublishedEvent> events)
    {
        var marriages = FindMarriages(events);
        return marriages.Count switch
        {
            0 => null,
            > MostMarriagesToName => $"married {marriages.Count} times",
            _ => $"married {string.Join(", then ", marriages.Select(marriage => AddWhen(marriage.Partner!.Name, marriage)))}",
        };
    }

    private static string? DescribeDeath(IReadOnlyList<PublishedEvent> events)
    {
        if (events.FirstOrDefault(lifeEvent => lifeEvent.IsDeath) is not { Age: { } age } death)
        {
            return null;
        }

        var birth = events.FirstOrDefault(lifeEvent => lifeEvent.IsBirth);
        var isCertain = IsPlainYear(birth) && IsPlainYear(death);
        return $"died aged {(isCertain ? "" : "about ")}{age}";
    }

    private static bool IsPlainYear(PublishedEvent? lifeEvent) =>
        YearText.DescribeWhen(lifeEvent?.Date) is { } when && !when.Contains("about");

    private static string AddWhen(string text, PublishedEvent lifeEvent) =>
        YearText.DescribeWhen(lifeEvent.Date) is { } when ? $"{text} {when}" : text;

    [GeneratedRegex(@"\?|\b(maybe|possibly|perhaps|probably|unknown)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Doubt();
}
