using System.Globalization;
using Forebears.Generator.Publishing;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Site;

/// <summary>The parts shared by every page: the document head, header and page background.</summary>
public static class PageLayout
{
    public const string HomePath = "index.html";
    public const string SurnameListPath = "surnames/index.html";
    public const string SearchPath = "search/index.html";
    public const string TreePath = "tree/index.html";

    /// <summary>Search, with help to find the reader's own page.</summary>
    public const string FindMePath = $"{SearchPath}?me";

    /// <summary>
    /// Goes in "data-for" on parts of a page that are shown only to some readers. These are for "Everyone",
    /// for readers who have not chosen a side yet, and for browsers without JavaScript.
    /// </summary>
    public const string ForEveryone = "everyone none";

    /// <param name="title">Null for the home page, which has only the site's name.</param>
    /// <param name="pathToRoot">The relative path from the page to the top of the site, such as "../".</param>
    public static Html Render(PublishedSite site, string? title, FamilyLine? line, string pathToRoot, Html content)
    {
        return Html.Of($"""
        <!doctype html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="robots" content="noindex, nofollow">
        <meta name="referrer" content="no-referrer">
        <title>{(title is null ? site.SiteName : $"{title} – {site.SiteName}")}</title>
        <script src="{pathToRoot}assets/scripts/me.js"></script>
        <script src="{pathToRoot}assets/scripts/side.js" data-side-count="{site.Lines.Count}"{(title is null ? Html.Of($" data-asks-for-side") : Html.Empty)}></script>
        <script src="{pathToRoot}assets/scripts/portrait.js"></script>
        <link rel="stylesheet" href="{pathToRoot}{LineStyles.Path}">
        <link rel="stylesheet" href="{pathToRoot}assets/site.css">
        </head>
        <body class="{LineClass(line)}">
        <a class="skip-link" href="#content">Skip to the page</a>
        <header class="site-header">
        <p class="site-name"><a href="{pathToRoot}{HomePath}">{site.SiteName}</a></p>
        <nav class="site-links" aria-label="Site">{RenderSiteLink("Home", HomePath)} {RenderSiteLink("Tree", TreePath)} {RenderSiteLink("Surnames", SurnameListPath)} {RenderSiteLink("Search", SearchPath)}</nav>
        {RenderChosenSide(site, pathToRoot)}
        </header>
        <script src="{pathToRoot}assets/scripts/me-menu.js"></script>
        {content}
        </body>
        </html>

        """);

        Html RenderSiteLink(string name, string path) =>
            Html.Of($"""<a href="{pathToRoot}{path}"{((title ?? "Home") == name ? Html.Of($" aria-current=\"page\"") : Html.Empty)}>{name}</a>""");
    }

    /// <summary>
    /// Who the reader is, if they have said so, and the side that the site shows, which opens a list of all of them. It has
    /// a name for every possible side, and the styles show only the chosen one. The list holds links, so that moving through it
    /// with a keyboard changes nothing.
    /// </summary>
    private static Html RenderChosenSide(PublishedSite site, string pathToRoot)
    {
        return Html.Of($"""
            <details class="chosen-side">
            <summary><span class="chosen-names"><span><span class="for-side for-screen-readers" data-for="{string.Join(" ", Enumerable.Range(1, LineColours.Count))} everyone">Showing: </span>{Html.Each(site.Lines, line => RenderName(line.Name, line))}{RenderName("Everyone", null)}<span class="for-side" data-for="none">Choose your side of the family</span></span><span class="for-me"><span class="for-screen-readers">. You are </span><span class="me-name"></span></span></span></summary>
            <div class="side-menu">
            <p class="for-me">You are <span class="me-tab"><b class="me-name"></b><button type="button" aria-label="This is not me" title="This is not me"></button></span></p>
            <p class="for-no-me"><a href="{pathToRoot}{FindMePath}">Who are you?</a></p>
            <p class="side-menu-heading" id="side-menu-heading">Show</p>
            <ul aria-labelledby="side-menu-heading">
            {Html.Each(site.Lines, line => RenderChoice(line.Name, line))}
            {RenderChoice("Everyone", null)}
            </ul>
            </div>
            </details>
            """);

        Html RenderName(string name, FamilyLine? line) =>
            Html.Of($"""<span class="line-label for-side {LineClass(line)}" data-for="{SideName(line)}">{name}</span>""");

        Html RenderChoice(string name, FamilyLine? line) => Html.Of($"""
            <li><a class="{LineClass(line)}" href="{SideLink(line, pathToRoot)}"><span class="line-label">{name}</span> <span class="current-choice for-side" data-for="{SideName(line)}">Showing</span></a></li>

            """);
    }

    /// <summary>Repeats a template for each side, then for everyone. The styles show only the reader's own.</summary>
    public static Html ForEachSide(PublishedSite site, Func<FamilyLine?, string, Html> template) => Html.Join(site.Lines
        .Select(line => template(line, SideName(line)))
        .Append(template(null, ForEveryone)));

    public static string CountPeople(int count) => count == 1 ? "1 person" : $"{count} people";

    public static string LineClass(FamilyLine? line) => line is null ? "line-none" : $"line-{line.Number}";

    /// <summary>What the address, the styles and side.ts call a side, such as "2". Null is for everyone.</summary>
    public static string SideName(FamilyLine? line) => line?.Number.ToString(CultureInfo.InvariantCulture) ?? "everyone";

    /// <summary>Opens the side's home page, and makes it the side that the site shows.</summary>
    public static string SideLink(FamilyLine? line, string pathToRoot) => $"{pathToRoot}{HomePath}?side={SideName(line)}";

    /// <summary>A line's colour, always with its name so that colour is never the only clue.</summary>
    public static Html LineLabel(FamilyLine line) =>
        Html.Of($"""<span class="line-label {LineClass(line)}">{line.Name}</span>""");
}
