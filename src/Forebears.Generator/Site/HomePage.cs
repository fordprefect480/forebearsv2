using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>
/// The question about the reader's side of the family, and a home page for each answer. All of them are in one
/// file, so that the site has a single front door. The styles show the right one.
/// </summary>
public static class HomePage
{
    private const int MostPhotos = 6;
    private const int MostSurnames = 12;

    public static Html Render(PublishedSite site) => PageLayout.Render(site, title: null, line: null, pathToRoot: "", Html.Of($"""
        <main id="content">
        {DailyPersonParts.RenderTemplates(site)}
        {RenderQuestion(site)}
        {PageLayout.ForEachSide(site, (line, audience) => RenderSide(site, line, audience))}
        </main>
        <script src="assets/scripts/daily-choice.js"></script>
        <script src="assets/scripts/daily-person.js"></script>
        """));

    private static Html RenderQuestion(PublishedSite site) => Html.Of($"""
        <div class="plain-page question">
        <h1>Which side of the family are you from?</h1>
        <p>The site will show that side first. You can still open everyone’s pages, and you can change this at any time.</p>
        <ul class="side-choices">
        {RenderSideChoices(site)}
        <li class="everyone"><a class="side-choice line-none" href="{PageLayout.HomePath}?side=everyone"><span><b>Show everyone</b></span></a></li>
        </ul>
        <p class="find-yourself">Or <a href="{PageLayout.FindMePath}">find yourself by name</a>, and the site will also say how everyone is related to you.</p>
        </div>
        """);

    private static Html RenderSideChoices(PublishedSite site) => Html.Each(site.Lines, line => Html.Of($"""
        <li><a class="side-choice {PageLayout.LineClass(line)}" href="{PageLayout.HomePath}?side={line.Number}"><span><b>{line.Name}</b></span></a></li>

        """));

    /// <summary>The way back to the families once the question has been answered.</summary>
    private static Html RenderFamilies(PublishedSite site) => Html.Of($"""
        <nav class="families needs-script" aria-label="Families">
        <p>Choose a family, or search for anyone by name.</p>
        <ul class="side-choices">
        {RenderSideChoices(site)}
        </ul>
        </nav>
        """);

    /// <param name="line">Null for everyone.</param>
    private static Html RenderSide(PublishedSite site, FamilyLine? line, string audience)
    {
        var highlights = line is null ? null : LineHighlights.Find(site, line);
        var searchBoxId = $"search-{line?.Number.ToString() ?? "everyone"}";
        return Html.Of($"""
            <div class="book home for-side {PageLayout.LineClass(line)}" data-for="{audience}">
            <div class="page">
            {(line is null ? Html.Of($"<noscript><p class=\"notice\">Search and choosing your side of the family need JavaScript, which is turned off in this browser.</p></noscript>") : Html.Empty)}
            <div class="home-start">
            <h1>{line?.FamilyName ?? "Explore the family"}</h1>
            {(line is null ? RenderFamilies(site) : Html.Empty)}
            <section class="find-someone needs-script">
            <h2>Find someone</h2>
            <form class="search-form" role="search" action="{PageLayout.SearchPath}">
            <label for="{searchBoxId}">Type a name or a place</label>
            <input id="{searchBoxId}" name="q" type="search" autocomplete="off">
            <button class="button">Search</button>
            </form>
            {Html.IfAny(line, family => RenderTreeLink(site.TreeStartsByLine[family.Number - 1]))}
            </section>
            {Html.IfAny(line, family => DailyPersonParts.RenderPlace(site, family))}
            </div>
            {Html.IfAny(highlights, found => LineHighlightsParts.RenderPeople(found, site.CurrentYear))}
            {Html.IfAny(highlights, LineHighlightsParts.RenderNumbers)}
            {Html.IfAny(line, family => RenderPhotos(site, family))}
            {RenderSurnames(site, line)}
            {PageParts.RenderCorrection(site, site.SiteName)}
            </div>
            {RenderSideTabs(site, line)}
            </div>

            """);
    }

    /// <summary>Opens the tree on the side's starting person, who is a grandparent, with only their ancestors and partners.</summary>
    private static Html RenderTreeLink(PersonLink start) => Html.Of($"""
        <p class="open-tree"><a class="button" href="{PageLayout.TreePath}#person={start.GrampsId}&amp;down=0&amp;details=closed">Open tree<span class="for-screen-readers"> at {start.Name}</span></a></p>
        """);

    private static Html RenderPhotos(PublishedSite site, FamilyLine line)
    {
        var photos = ChoosePhotos(site, line);
        return photos.Count == 0 ? Html.Empty : Html.Of($"""
            <section>
            <h2>Photos</h2>
            {PageParts.RenderPhotoSelection(photos, "")}
            </section>
            """);
    }

    /// <summary>
    /// Prefers photos with captions and those on the most pages, such as a family group. Each comes from a different
    /// page where possible, so that one person's album does not fill the space.
    /// </summary>
    public static IReadOnlyList<PublishedImagePage> ChoosePhotos(PublishedSite site, FamilyLine line)
    {
        return site.ImagePages
            .Where(photo => !photo.IsScan)
            .Where(photo => photo.Branches?.Contains(line.Number) == true)
            .OrderByDescending(photo => photo.Image.Caption is not null)
            .ThenByDescending(photo => photo.UsedOn.Count)
            .GroupBy(photo => photo.UsedOn[0])
            .SelectMany(group => group.Select((photo, position) => (photo, position)))
            .OrderBy(entry => entry.position)
            .Select(entry => entry.photo)
            .Take(MostPhotos)
            .ToList();
    }

    private static Html RenderSurnames(PublishedSite site, FamilyLine? line)
    {
        // Surnames shared by equally many people stay in alphabetical order.
        var surnames = site.Surnames
            .Where(surname => surname.Name is not null && surname.CountPeople(line?.Number) > 0)
            .OrderByDescending(surname => surname.CountPeople(line?.Number))
            .ToList();
        return surnames.Count == 0 ? Html.Empty : Html.Of($"""
            <section>
            <h2>{(surnames.Count > MostSurnames ? "Most common surnames" : "Surnames")}</h2>
            <ul class="surnames">
            {Html.Each(surnames.Take(MostSurnames), surname => Html.Of($"""
            <li>{PageParts.RenderLink(surname.Page, "")} <span>{PageLayout.CountPeople(surname.CountPeople(line?.Number))}</span></li>

            """))}
            </ul>
            {(surnames.Count > MostSurnames ? Html.Of($"""<p class="more"><a href="{PageLayout.SurnameListPath}">See all {surnames.Count} surnames</a></p>""") : Html.Empty)}
            </section>
            """);
    }

    /// <summary>On larger screens, index tabs switch between sides. Phones use the list in the header.</summary>
    private static Html RenderSideTabs(PublishedSite site, FamilyLine? current) => Html.Of($"""
        <nav class="side-tabs needs-script" aria-label="Sides of the family">
        <ul>
        {Html.Each(site.Lines, line => RenderTab(line.Name, line.Number.ToString(), line, line == current))}
        {RenderTab("Everyone", "everyone", null, current is null)}
        </ul>
        </nav>
        """);

    private static Html RenderTab(string name, string side, FamilyLine? line, bool isCurrent) => Html.Of($"""
        <li><a class="{PageLayout.LineClass(line)}" href="{PageLayout.HomePath}?side={side}"{(isCurrent ? Html.Of($" aria-current=\"page\"") : Html.Empty)}>{name}</a></li>

        """);
}
