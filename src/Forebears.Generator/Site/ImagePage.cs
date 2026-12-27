using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>A photo or scan shown large, with its caption, links back to the pages that use it, and a way through a page's photos.</summary>
public static class ImagePage
{
    public static Html Render(PublishedImagePage imagePage, PublishedSite site)
    {
        var image = imagePage.Image;
        var picture = Html.Of($"""<img src="{PageParts.FullImagePath(image)}"{(imagePage.IsScan ? Html.Empty : RenderSmallerChoice(image))} width="{image.Width}" height="{image.Height}" alt="{imagePage.Title}">""");
        return PageParts.RenderPage(
            site,
            new PageLink(image.PagePath, imagePage.Title),
            Path.GetFileNameWithoutExtension(image.FileName),
            imagePage.Line,
            Html.Of($"""
                <div class="introduction introduction-plain">
                <h1 class="image-title">{imagePage.Title}</h1>
                <p>Back to {Html.Join(imagePage.UsedOn.Select(page => RenderBackLink(page, imagePage, site)), ", ")}</p>
                {RenderSteps(imagePage)}
                {(imagePage.IsScan
                    ? Html.Of($"""<div class="large-scan" tabindex="0" role="region" aria-label="Scan. Scroll sideways to see all of it.">{picture}</div>""")
                    : Html.Of($"""<div class="large-photo" style="{PageParts.DescribeShape(image)}">{picture}</div>"""))}
                </div>
                """),
            [],
            imagePage.Branches);
    }

    /// <summary>
    /// Lets the browser load the smaller copy where that is just as sharp, such as on phones, so that stepping
    /// through photos is quick. The sizes match the width that the styles give to a large photo.
    /// </summary>
    private static Html RenderSmallerChoice(PublishedImage image)
    {
        if (image.SmallFileName == image.FileName)
        {
            return Html.Empty;
        }

        var smallWidth = image.Width * SmallImageMaker.SmallSize / Math.Max(image.Width, image.Height);
        var shape = string.Create(CultureInfo.InvariantCulture, $"{(double)image.Width / image.Height:0.####}");
        return Html.Of($" srcset=\"{PageParts.SmallImagePath(image)} {smallWidth}w, {PageParts.FullImagePath(image)} {image.Width}w\" sizes=\"(min-width: 48rem) min(60rem, max(22rem, 100vh - 21rem) * {shape}), 100vw\"");
    }

    /// <summary>Goes back to the photo itself, because a page can have many.</summary>
    private static Html RenderBackLink(PageLink page, PublishedImagePage imagePage, PublishedSite site) =>
        PageParts.RenderLink(page, site, imagePage.Albums.Any(album => album.Page == page) ? $"#{imagePage.Image.PhotoId}" : "");

    /// <summary>
    /// A photo can be on several pages, so there is a set of buttons for each. The script shows the set for the page
    /// the reader came from. Without it, the first is shown.
    /// </summary>
    private static Html RenderSteps(PublishedImagePage imagePage)
    {
        var albums = imagePage.Albums.Where(album => album.Count > 1).ToList();
        return albums.Count == 0 ? Html.Empty : Html.Of($"""
            {Html.Each(albums, album => Html.Of($"""
            <nav class="photo-steps" data-from="{album.Page.Path}" aria-label="Photos from the page of {album.Page.Title}"{(album == albums[0] ? Html.Empty : Html.Of($" hidden"))}>
            <p>Photo {album.Number} of {album.Count}{(albums.Count == 1 ? "" : $" from the page of {album.Page.Title}")}</p>
            {RenderStep("Previous", "prev", album.Previous, album.Page)}
            {RenderStep("Next", "next", album.Next, album.Page)}
            </nav>

            """))}
            <script src="{PageParts.PathToRoot}assets/scripts/photo.js"></script>
            """);
    }

    /// <summary>At either end the button stays, greyed out, so that the other one does not move.</summary>
    private static Html RenderStep(string name, string relation, PublishedImage? image, PageLink album) => image is null
        ? Html.Of($"""<span class="button unavailable">{name}</span>""")
        : Html.Of($"""<a class="button" rel="{relation}" href="{PageParts.ImagePagePath(image, album)}">{name}</a>""");
}
