using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>The parts shared by every page: the document head, header and page background.</summary>
public static class PageLayout
{
    /// <param name="pathToRoot">The relative path from the page to the top of the site, such as "../".</param>
    public static Html Render(PublishedSite site, string title, FamilyLine? line, string pathToRoot, Html content) => Html.Of($"""
        <!doctype html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="robots" content="noindex, nofollow">
        <meta name="referrer" content="no-referrer">
        <title>{title} – {site.SiteName}</title>
        <link rel="stylesheet" href="{pathToRoot}assets/site.css">
        </head>
        <body class="{LineClass(line)}">
        <a class="skip-link" href="#content">Skip to the page</a>
        <header class="site-header"><p class="site-name">{site.SiteName}</p></header>
        {content}
        </body>
        </html>

        """);

    public static string LineClass(FamilyLine? line) => line is { Number: <= 4 } ? $"line-{line.Number}" : "line-none";

    /// <summary>A line's colour, always with its name so that colour is never the only clue.</summary>
    public static Html LineLabel(FamilyLine line) =>
        Html.Of($"""<span class="line-label {LineClass(line)}">{line.Name}</span>""");
}
