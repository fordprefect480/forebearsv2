using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>The search box. The browser code finds and shows the results.</summary>
public static class SearchPage
{
    public const string DataPath = "search/search-data.js";

    public static Html Render(PublishedSite site) => PageLayout.Render(site, "Search", line: null, PageParts.PathToRoot, Html.Of($"""
        <main class="plain-page" id="content">
        <h1>Search</h1>
        <noscript><p class="notice">Search needs JavaScript, which is turned off in this browser. You can still find people from the list of <a href="{PageParts.PathToRoot}{PageLayout.SurnameListPath}">surnames</a>.</p></noscript>
        <p class="notice" id="find-yourself" hidden>To find yourself, type your name and open your page. Then choose “This is me”. Only this browser will know.</p>
        <form class="search-form needs-script" role="search" id="search-form">
        <label for="search-box">Type a name or a place</label>
        <input id="search-box" name="q" type="search" autocomplete="off">
        <button class="button">Search</button>
        </form>
        <p class="search-status" id="search-status"></p>
        <p class="for-screen-readers" id="search-announcement" role="status"></p>
        <div id="search-results"></div>
        {PageParts.RenderCorrection(site, "Search")}
        </main>
        <script src="{PageParts.PathToRoot}{DataPath}"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/search-matching.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/search.js"></script>
        """));
}
