using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>A photo or scan shown large, with its caption and links back to the pages that use it.</summary>
public static class ImagePage
{
    public static Html Render(PublishedImagePage imagePage, PublishedSite site)
    {
        var image = imagePage.Image;
        var picture = Html.Of($"""<img src="{PageParts.FullImagePath(image)}" width="{image.Width}" height="{image.Height}" alt="{imagePage.Title}">""");
        return PageParts.RenderPage(
            site,
            new PageLink(image.PagePath, imagePage.Title),
            Path.GetFileNameWithoutExtension(image.FileName),
            line: null,
            Html.Of($"""
                <div class="introduction introduction-plain">
                <h1 class="image-title">{imagePage.Title}</h1>
                <p>Back to {Html.Join(imagePage.UsedOn.Select(page => PageParts.RenderLink(page, site)), ", ")}</p>
                {(imagePage.IsScan
                    ? Html.Of($"""<div class="large-scan" tabindex="0" role="region" aria-label="Scan. Scroll sideways to see all of it.">{picture}</div>""")
                    : Html.Of($"""<div class="large-photo">{picture}</div>"""))}
                </div>
                """),
            [],
            imagePage.Branches);
    }
}
