using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The people and families in the tree. Like the templates, it sees only what may be published. relationship.ts describes the
/// same data for the browser's code, so change both together.
/// </summary>
public static class TreeData
{
    public static string Create(PublishedSite site)
    {
        var data = new
        {
            LineNames = site.Lines.Select(line => line.Name),
            Start = site.TreeStart.GrampsId,
            StartsByLine = site.TreeStartsByLine.Select(person => person.GrampsId),
            People = site.People.Select(person => new
            {
                Id = person.Link.GrampsId,
                person.Link.Name,
                person.Surname,
                Dates = person.Link.Dates?.InYears,
                ShortDates = person.Link.Dates is { } dates && dates.InFewLetters != dates.InYears ? dates.InFewLetters : null,
                HasNoDates = person.Link.Dates is { AreKnown: false } ? true : (bool?)null,
                Line = person.Link.Line?.Number,
                Branches = person.Link.Branches.ToList(),
                Page = person.Link.Page.Path,
                Sex = person.Gender switch
                {
                    Gender.Female => "female",
                    Gender.Male => "male",
                    _ => null,
                },
                Portrait = person.Portrait?.ThumbnailFileName,
                person.Summary,
                Parents = person.Parents.Count == 0 ? null : person.Parents.Select(CreateRelative),
            }),
            Families = site.Families.Select(family => new
            {
                Id = family.GrampsId,
                Partners = family.Partners.Select(partner => partner.GrampsId),
                Children = family.Children.Select(CreateRelative),
            }),
        };
        return DataScript.Create("treeData", data);
    }

    private static object CreateRelative(PersonLink relative) => new
    {
        Id = relative.GrampsId,
        Relationship = relative.Relationship?.Words,
        ShortRelationship = relative.Relationship is { } relationship && relationship.ShortWords != relationship.Words ? relationship.ShortWords : null,
        Kind = relative.Relationship is null ? null : NameKind(relative.Relationship.Kind),
    };

    /// <summary>The names in RelationshipKind in relationship.ts.</summary>
    public static string NameKind(RelationshipKind kind) => kind switch
    {
        RelationshipKind.Adoption => "adoption",
        RelationshipKind.Step => "step",
        RelationshipKind.Foster => "foster",
        RelationshipKind.DiffersByParent => "differs",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind is not between a parent and child."),
    };
}
