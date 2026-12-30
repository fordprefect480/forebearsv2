using System.Globalization;
using System.Text.RegularExpressions;

namespace Forebears.Generator.Publishing;

/// <summary>
/// The people a home page can introduce, one each day. The reader's browser chooses, because only it knows today's
/// date. Everything comes from what the site already shows, and nobody treated as living is included.
/// </summary>
public static partial class DailyPeople
{
    /// <summary>People without photos join in only if there are too few faces for a new one each day for two weeks.</summary>
    private const int EnoughTurns = 14;

    /// <param name="line">Null for everyone.</param>
    /// <returns>Those with the most to read first. Empty if there would be only one, so that no home page is about a single person.</returns>
    public static IReadOnlyList<DailyPerson> Find(PublishedSite site, FamilyLine? line)
    {
        var people = site.People
            .Where(person => !person.IsTreatedAsLiving && person.HasPublicName && person.Summary is not null)
            .Where(person => line is null || person.Link.Line == line)
            .OrderByDescending(LineHighlights.MeasureResearch)
            .ToList();
        if (people.Count < 2)
        {
            return [];
        }

        var faceCount = people.Count(person => person.Portrait is not null);
        var turns = people
            .OrderByDescending(person => person.Portrait is not null)
            .Take(Math.Max(faceCount, EnoughTurns))
            .ToHashSet();
        return people
            .Select(person => new DailyPerson(person, turns.Contains(person), FindAnniversaries(person)))
            .Where(person => person.TakesTurns || person.Anniversaries.Count > 0)
            .ToList();
    }

    private static List<Anniversary> FindAnniversaries(PublishedPerson person) => person.Events
        .Where(lifeEvent => lifeEvent.IsBirth || (lifeEvent.Child is null && lifeEvent.Title == "Marriage"))
        .Where(lifeEvent => lifeEvent.Date is not null && ExactDay().IsMatch(lifeEvent.Date) && lifeEvent.Start is { } start && start.First == start.Last)
        .Select(lifeEvent => new Anniversary(lifeEvent.Start!.Value.First, lifeEvent.IsBirth ? "Born" : lifeEvent.Partner is null ? "Married" : $"Married {lifeEvent.Partner.Name}"))
        .ToList();

    /// <summary>Leaves out "about 2 March 1901" and dates in other calendars, whose day may not be the true one.</summary>
    [GeneratedRegex(@"^\d{1,2} \p{L}+ \d{3,4}$")]
    private static partial Regex ExactDay();
}

/// <param name="TakesTurns">False for someone introduced only on their anniversaries.</param>
public sealed record DailyPerson(PublishedPerson Person, bool TakesTurns, IReadOnlyList<Anniversary> Anniversaries);

/// <param name="WhatHappened">Such as "Born" or "Married Beatrice Birch".</param>
public sealed record Anniversary(DateOnly Date, string WhatHappened)
{
    /// <summary>The day of the year as the browser compares it, such as "3-2" for 2 March.</summary>
    public string Day => string.Create(CultureInfo.InvariantCulture, $"{Date.Month}-{Date.Day}");
}
