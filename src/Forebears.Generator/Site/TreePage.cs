using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>The interactive tree. The browser code draws it.</summary>
public static class TreePage
{
    public const string DataPath = "tree/tree-data.js";

    public static Html Render(PublishedSite site) => PageLayout.Render(site, "Tree", line: null, PageParts.PathToRoot, Html.Of($"""
        <main class="plain-page tree-page" id="content">
        <h1 class="for-screen-readers">Family tree</h1>
        <noscript><p class="notice">The tree needs JavaScript, which is turned off in this browser. Each person’s page also lists their family, and you can find people from the list of <a href="{PageParts.PathToRoot}{PageLayout.SurnameListPath}">surnames</a>.</p></noscript>
        <p class="notice" id="tree-unknown" hidden>The person in this link is not in the tree, so it has opened at the start.</p>
        <div class="tree-frame needs-script">
        <div class="tree-stage">
        <div class="tree" id="tree" role="group" aria-label="Family tree" aria-describedby="tree-help"></div>
        <p class="tree-problem" id="tree-problem">The tree could not be loaded. Try opening this page again, or find people from the list of <a href="{PageParts.PathToRoot}{PageLayout.SurnameListPath}">surnames</a>.</p>
        <section class="tree-person" id="tree-person" aria-label="The person at the centre"></section>
        </div>
        <div class="tree-controls">
        <div class="tree-tools">
        <div class="tree-zoom"><button class="go-home" id="tree-start" type="button" aria-label="Back to start" title="Back to start" disabled></button></div>
        <div class="tree-zoom"><button class="zoom-out" id="tree-zoom-out" type="button" aria-label="Zoom out" title="Zoom out"></button><button class="zoom-in" id="tree-zoom-in" type="button" aria-label="Zoom in" title="Zoom in"></button></div>
        </div>
        <button class="quiet-button" id="tree-younger" type="button" hidden>Younger generation</button>
        <p class="tree-me" id="tree-me" hidden>You are <span class="tree-me-tab"><b id="tree-me-name"></b><button id="tree-me-clear" type="button" aria-label="This is not me" title="This is not me"></button></span></p>
        <p class="tree-help" id="tree-help">Use the arrow keys to move between people, and Enter to choose one.</p>
        </div>
        </div>
        <p class="tree-note" id="tree-repeats" hidden>A number such as <b>×2</b> marks someone who is in this view more than once, because relatives married.</p>
        <p class="for-screen-readers" id="tree-announcement" role="status"></p>
        {PageParts.RenderCorrection(site, "Family tree")}
        </main>
        <script src="{PageParts.PathToRoot}{DataPath}"></script>
        <script src="{PageParts.PathToRoot}assets/family-chart/d3.min.js"></script>
        <script src="{PageParts.PathToRoot}assets/family-chart/family-chart.min.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/relationship.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/tree-view.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/card-name.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/marriage-lines.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/tree.js"></script>
        """));
}
