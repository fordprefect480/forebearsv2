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
        var uses = people.SelectMany(person => FindUses(person.Link.Page, person.Link.Branches, person.Photos, person.Documents, person.Link.Line))
            .Concat(families.SelectMany(family => FindUses(family.Page, family.Branches, family.Photos, family.Documents, family.Line)))
            .Concat(places.SelectMany(place => FindUses(place.Page, place.Branches, place.Photos, place.Documents, line: null)))
            .Concat(sources.SelectMany(source => source.Scans.Select(scan => new ImageUse(scan, source.Page, null, $"Scan from {source.Page.Title}", null, null))));
        return uses
            .GroupBy(use => use.Image)
            .Select(group => new PublishedImagePage(
                group.Key,
                group.Key.Caption ?? group.First().TitleWithoutCaption,
                group.Any(use => use.IsScan),
                group.Select(use => use.Page).Distinct().ToList(),
                group.All(use => use.Branches is null) ? null : BranchNumbers.Combine(group.Select(use => use.Branches ?? default)),
                FindSharedLine(group),
                group.Select(use => use.Album).OfType<AlbumPosition>().ToList()))
            .ToList();
    }

    private static IEnumerable<ImageUse> FindUses(PageLink page, BranchNumbers branches, IReadOnlyList<PublishedImage> photos, IEnumerable<PublishedDocument> documents, FamilyLine? line) =>
        photos.Select((photo, index) => new ImageUse(photo, page, branches, $"Photo of {page.Title}", line, FindPosition(page, photos, index)))
            .Concat(documents.SelectMany(document => document.Scans.Select(scan => new ImageUse(scan, page, branches, $"Scan from {document.Source.Title}", line, null))));

    private static AlbumPosition FindPosition(PageLink page, IReadOnlyList<PublishedImage> photos, int index) =>
        new(page, index + 1, photos.Count, photos.ElementAtOrDefault(index - 1), photos.ElementAtOrDefault(index + 1));

    private static FamilyLine? FindSharedLine(IEnumerable<ImageUse> uses)
    {
        var lines = uses.Select(use => use.Line).OfType<FamilyLine>().Distinct().ToList();
        return lines.Count == 1 ? lines[0] : null;
    }

    /// <param name="Album">Null for a scan, which belongs to a source and not to a page's photos.</param>
    private sealed record ImageUse(PublishedImage Image, PageLink Page, BranchNumbers? Branches, string TitleWithoutCaption, FamilyLine? Line, AlbumPosition? Album)
    {
        public bool IsScan => Album is null;
    }
}
