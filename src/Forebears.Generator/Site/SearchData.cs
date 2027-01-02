using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The names that search looks through. Like the templates, it sees only what may be published. search-matching.ts describes
/// the same data for the browser's code, so change both together.
/// </summary>
public static class SearchData
{
    public static string Create(PublishedSite site)
    {
        var data = new
        {
            LineNames = site.Lines.Select(line => line.Name),
            People = site.Surnames.SelectMany(surname => surname.People).Join(
                site.People,
                link => link.GrampsId,
                person => person.Link.GrampsId,
                (link, person) => new
                {
                    link.Name,
                    OtherNames = person.OtherNames.Count == 0 ? null : person.OtherNames,
                    Dates = link.Dates?.InFull,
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
        return DataScript.Create("searchData", data);
    }
}
