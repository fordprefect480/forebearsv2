namespace Forebears.Generator.Publishing;

/// <summary>Makes a page for each photo and scan. It works only from finished pages, so it cannot bring back anything hidden.</summary>
internal static class ImagePageBuilder
{
    public static List<PublishedImagePage> CreatePages(
        IEnumerable<PublishedPerson> people,
        IEnumerable<PublishedFamily> families,
        IEnumerable<PublishedPlace> places,
        IEnumerable<PublishedSource> sources)
    {
        var uses = people.SelectMany(person => FindUses(person.Link.Page, person.Photos, person.Documents))
            .Concat(families.SelectMany(family => FindUses(family.Page, family.Photos, family.Documents)))
            .Concat(places.SelectMany(place => FindUses(place.Page, place.Photos, place.Documents)))
            .Concat(sources.SelectMany(source => source.Scans.Select(scan => new ImageUse(scan, source.Page, $"Scan from {source.Page.Title}", true))));
        return uses
            .GroupBy(use => use.Image)
            .Select(group => new PublishedImagePage(
                group.Key,
                group.Key.Caption ?? group.First().TitleWithoutCaption,
                group.Any(use => use.IsScan),
                group.Select(use => use.Page).Distinct().ToList()))
            .ToList();
    }

    private static IEnumerable<ImageUse> FindUses(PageLink page, IEnumerable<PublishedImage> photos, IEnumerable<PublishedDocument> documents) =>
        photos.Select(photo => new ImageUse(photo, page, $"Photo of {page.Title}", false))
            .Concat(documents.SelectMany(document => document.Scans.Select(scan => new ImageUse(scan, page, $"Scan from {document.Source.Title}", true))));

    private sealed record ImageUse(PublishedImage Image, PageLink Page, string TitleWithoutCaption, bool IsScan);
}
