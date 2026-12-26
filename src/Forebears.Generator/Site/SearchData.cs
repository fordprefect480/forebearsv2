using System.Text.Json;
using System.Text.Json.Serialization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The names that search looks through. It is a script, not a data file, because browsers do not let a page
/// opened from a folder load data files. Like the templates, it sees only what may be published.
/// </summary>
public static class SearchData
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
            LineNames = site.Branches.Select(branch => branch.Line.Name),
            People = site.Surnames.SelectMany(surname => surname.People).Join(
                site.People,
                link => link.GrampsId,
                person => person.Link.GrampsId,
                (link, person) => new
                {
                    link.Name,
                    OtherNames = person.OtherNames.Count == 0 ? null : person.OtherNames,
                    link.Dates,
                    Line = link.Line?.Number,
                    Branches = link.Branches.ToList(),
                    Page = link.Page.Path,
                }),
            Places = site.Places.Select(place => new
            {
                place.Name,
                Within = place.EnclosedBy.Count == 0 ? null : string.Join(", ", place.EnclosedBy.Select(outer => outer.Title)),
                Branches = place.Branches.ToList(),
                Page = place.Page.Path,
            }),
        };
        return $"const searchData = {JsonSerializer.Serialize(data, SerializerOptions)};\n";
    }
}
