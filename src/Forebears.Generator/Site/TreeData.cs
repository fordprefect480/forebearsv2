using System.Text.Json;
using System.Text.Json.Serialization;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The people and families in the tree. Like the search data, it is a script because browsers do not let a page opened
/// from a folder load data files, and it sees only what may be published.
/// </summary>
public static class TreeData
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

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
                Dates = person.Link.Dates is { } dates ? YearText.Shorten(dates) : null,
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
        return $"const treeData = {JsonSerializer.Serialize(data, SerializerOptions)};\n";
    }

    private static object CreateRelative(PersonLink relative) => new { Id = relative.GrampsId, relative.Relationship };
}
