using System.Text.RegularExpressions;

namespace Forebears.Generator.Publishing;

/// <summary>
/// A last check, after the privacy rules, that no page says more about someone living than it may. It stops the build, so that a
/// mistake in <see cref="PublishedSiteBuilder"/> never reaches the website.
/// </summary>
public static partial class LivingDetailsCheck
{
    /// <param name="livingIds">The Gramps IDs of everyone who is or may be living.</param>
    public static void ThrowIfAnyAreShown(IReadOnlyCollection<PublishedPerson> people, IReadOnlyCollection<PublishedFamily> families, IReadOnlySet<string> livingIds)
    {
        var pages = people.Where(person => livingIds.Contains(person.Link.GrampsId) && (person != KeepAllowed(person) || person.Parents.Any(RevealsAdoption))).Select(person => person.Link.GrampsId)
            .Concat(people.Where(person => person.Couples.SelectMany(couple => couple.Children).Any(IsLivingAdoptedChild)).Select(person => person.Link.GrampsId))
            .Concat(families.Where(family => family.Children.Any(IsLivingAdoptedChild)).Select(family => family.GrampsId))
            .Concat(families.Where(family => SaysTooMuch(family, livingIds)).Select(family => family.GrampsId))
            .Distinct()
            .ToList();
        if (pages.Count > 0)
        {
            throw new UserFacingException($"The website was not built, because these pages would show details of living people: {string.Join(", ", pages)}. This is a mistake in the program, not in your tree.");
        }

        bool IsLivingAdoptedChild(PersonLink child) => livingIds.Contains(child.GrampsId) && RevealsAdoption(child);

        static bool RevealsAdoption(PersonLink relative) => relative.Relationship?.RevealsAdoption == true;
    }

    /// <summary>
    /// Copies only what may be shown, and everything else keeps its empty default. Anything added to the page of someone
    /// living therefore stops the build, until it is allowed here too.
    /// </summary>
    private static PublishedPerson KeepAllowed(PublishedPerson person) => new()
    {
        Link = person.Link with { Dates = null },
        Surname = person.Surname,
        HasPublicName = person.HasPublicName,
        IsTreatedAsLiving = true,
        Gender = person.Gender,
        Parents = person.Parents,
        ParentFamilies = person.ParentFamilies,
        Couples = person.Couples,
        Siblings = person.Siblings,
        HalfSiblings = person.HalfSiblings,
        Next = person.Next,
    };

    private static bool SaysTooMuch(PublishedFamily family, IReadOnlySet<string> livingIds)
    {
        var hasLivingPartner = family.Partners.Any(partner => livingIds.Contains(partner.GrampsId));
        return (hasLivingPartner && (family != KeepAllowed(family) || family.Marriage?.Town is not null))
            || family.Events.Any(lifeEvent => (hasLivingPartner || (lifeEvent.Child is { } child && livingIds.Contains(child.GrampsId))) && !HasOnlyYear(lifeEvent));
    }

    /// <summary>As for a person. Its events are checked one by one.</summary>
    private static PublishedFamily KeepAllowed(PublishedFamily family) => new()
    {
        GrampsId = family.GrampsId,
        Page = family.Page,
        Line = family.Line,
        Partners = family.Partners,
        Children = family.Children,
        HasLivingPartner = true,
        Marriage = family.Marriage,
        Events = family.Events,
        Next = family.Next,
    };

    private static bool HasOnlyYear(PublishedEvent lifeEvent) =>
        (lifeEvent.Date is null || (lifeEvent.Date.Parts?.HasOnlyYears == true && OnlyYears().IsMatch(lifeEvent.Date.Words)))
        && lifeEvent == new PublishedEvent(lifeEvent.Kind, lifeEvent.Title, Partner: null, lifeEvent.Date, Place: null, Description: null, Notes: [])
        {
            Child = lifeEvent.Child,
            Year = lifeEvent.Year,
        };

    /// <summary>Reads the words as well as the parts, so that a mistake in the wording would also be caught.</summary>
    [GeneratedRegex(@"^(in or )?(?=.*\d)(\b(about|before|after|between|and|from|to|est|\d{1,4})\b|[ .()])+$", RegexOptions.CultureInvariant)]
    private static partial Regex OnlyYears();
}
