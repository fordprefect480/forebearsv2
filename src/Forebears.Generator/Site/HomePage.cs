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
        {RenderQuestion(site)}
        {PageLayout.ForEachSide(site, (line, audience) => RenderSide(site, line, audience))}
        </main>
        """));

    private static Html RenderQuestion(PublishedSite site) => Html.Of($"""
        <div class="plain-page question">
        <h1>Which side of the family are you from?</h1>
        <p>The site will show that side first. You can still open everyone’s pages, and you can change this at any time.</p>
        <ul class="side-choices">
        {Html.Each(site.Branches, branch => Html.Of($"""
        <li><a class="side-choice {PageLayout.LineClass(branch.Line)}" href="{PageLayout.HomePath}?side={branch.Line.Number}">
        <span><b>{branch.Line.Name}</b> <span>{branch.StartingPerson.Link.Name}</span> {Html.IfAny(branch.StartingPerson.Link.Dates, dates => Html.Of($"<span>{dates}</span>"))}{RenderCurrentChoice(branch.Line.Number.ToString())}</span>
        {RenderSmallPortrait(branch.StartingPerson)}
        </a></li>

        """))}
        <li class="everyone"><a class="side-choice line-none" href="{PageLayout.HomePath}?side=everyone"><span><b>Show everyone</b>{RenderCurrentChoice("everyone")}</span></a></li>
        </ul>
        </div>
        """);

    /// <summary>For readers who have come back to the question, so that they can keep the side they have.</summary>
    private static Html RenderCurrentChoice(string side) => Html.Of($""" <span class="current-choice for-side" data-for="{side}">Your side now</span>""");

    /// <param name="line">Null for everyone.</param>
    private static Html RenderSide(PublishedSite site, FamilyLine? line, string audience)
    {
        var branch = site.Branches.FirstOrDefault(candidate => candidate.Line == line);
        var searchBoxId = $"search-{line?.Number.ToString() ?? "everyone"}";
        return Html.Of($"""
            <div class="book home for-side {PageLayout.LineClass(line)}" data-for="{audience}">
            <div class="page">
            {(line is null ? Html.Of($"<noscript><p class=\"notice\">Search and choosing your side of the family need JavaScript, which is turned off in this browser.</p></noscript>") : Html.Empty)}
            <h1>{line?.Name ?? "Everyone"}</h1>
            {(branch is null ? RenderAllStartingPeople(site) : RenderStartingPerson(branch))}
            <section class="find-someone needs-script">
            <h2>Find someone</h2>
            <form class="search-form" role="search" action="{PageLayout.SearchPath}">
            <label for="{searchBoxId}">Type a name or a place</label>
            <input id="{searchBoxId}" name="q" type="search" autocomplete="off">
            <button class="button">Search</button>
            </form>
            </section>
            {RenderPhotos(site, branch)}
            {RenderSurnames(site, line)}
            {PageParts.RenderCorrection(site, site.SiteName)}
            </div>
            {RenderSideTabs(site, line)}
            </div>

            """);
    }

    private static Html RenderStartingPerson(PublishedBranch branch)
    {
        var person = branch.StartingPerson;
        var hasStory = person.Events.Count + person.Notes.Count + person.Photos.Count + person.Documents.Count > 0;
        return Html.Of($"""
            <section class="starting-person">
            <h2>{person.Link.Name}</h2>
            {Html.IfAny(person.Link.Dates, dates => Html.Of($"""<p class="life-dates">{dates}</p>"""))}
            {Html.IfAny(person.Portrait, portrait => Html.Of($"""<img class="portrait" src="{PageParts.SmallImagePath(portrait, "")}" width="{portrait.Width}" height="{portrait.Height}" loading="lazy" alt="{person.Link.Name}">"""))}
            <p class="starting-person-link"><a class="button" href="{person.Link.Page.Path}">{(hasStory ? $"Read about {person.Link.Name}" : $"Open the page of {person.Link.Name}")}</a></p>
            </section>
            <div class="starting-family">
            {PersonPage.RenderFamilySummary(person, branch.Line)}
            </div>
            """);
    }

    private static Html RenderAllStartingPeople(PublishedSite site) => Html.Of($"""
        <ul class="starting-people">
        {Html.Each(site.Branches, branch => Html.Of($"""
        <li class="{PageLayout.LineClass(branch.Line)}">
        <div>
        {PageParts.RenderLink(branch.StartingPerson.Link.Page, "")}
        {Html.IfAny(branch.StartingPerson.Link.Dates, dates => Html.Of($"<p>{dates}</p>"))}
        <p>{PageLayout.LineLabel(branch.Line)}</p>
        </div>
        {RenderSmallPortrait(branch.StartingPerson)}
        </li>

        """))}
        </ul>
        """);

    private static Html RenderSmallPortrait(PublishedPerson person) =>
        Html.IfAny(person.Portrait, portrait => Html.Of($"""<img src="{PageParts.SmallImagePath(portrait, "")}" width="{portrait.Width}" height="{portrait.Height}" loading="lazy" alt="">"""));

    private static Html RenderPhotos(PublishedSite site, PublishedBranch? branch)
    {
        var photos = ChoosePhotos(site, branch);
        return photos.Count == 0 ? Html.Empty : Html.Of($"""
            <section>
            <h2>Photos</h2>
            {PageParts.RenderPhotoSelection(photos, "")}
            </section>
            """);
    }

    /// <summary>
    /// Prefers photos with captions and those on the most pages, such as a family group. Each comes from a different
    /// page where possible, so that one person's album does not fill the space. Portraits already shown are left out.
    /// </summary>
    public static IReadOnlyList<PublishedImagePage> ChoosePhotos(PublishedSite site, PublishedBranch? branch)
    {
        var shownPortraits = (branch is null ? site.Branches : [branch]).Select(shown => shown.StartingPerson.Portrait).ToHashSet();
        return site.ImagePages
            .Where(photo => !photo.IsScan && !shownPortraits.Contains(photo.Image))
            .Where(photo => branch is null || photo.Branches?.Contains(branch.Line.Number) == true)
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
        var surnames = site.Surnames.Where(surname => surname.Name is not null && surname.CountPeople(line?.Number) > 0).ToList();
        var mostCommon = surnames.OrderByDescending(surname => surname.CountPeople(line?.Number)).Take(MostSurnames).ToHashSet();
        return surnames.Count == 0 ? Html.Empty : Html.Of($"""
            <section>
            <h2>{(surnames.Count > MostSurnames ? "Most common surnames" : "Surnames")}</h2>
            <ul class="surnames">
            {Html.Each(surnames.Where(mostCommon.Contains), surname => Html.Of($"""
            <li>{PageParts.RenderLink(surname.Page, "")} <span>{PageLayout.CountPeople(surname.CountPeople(line?.Number))}</span></li>

            """))}
            </ul>
            {(surnames.Count > MostSurnames ? Html.Of($"""<p class="more"><a href="{PageLayout.SurnameListPath}">See all {surnames.Count} surnames</a></p>""") : Html.Empty)}
            </section>
            """);
    }

    /// <summary>On larger screens, index tabs switch between sides. Phones use "Change" in the header.</summary>
    private static Html RenderSideTabs(PublishedSite site, FamilyLine? current) => Html.Of($"""
        <nav class="side-tabs needs-script" aria-label="Sides of the family">
        <ul>
        {Html.Each(site.Branches, branch => RenderTab(branch.Line.Name, branch.Line.Number.ToString(), branch.Line, branch.Line == current))}
        {RenderTab("Everyone", "everyone", null, current is null)}
        </ul>
        </nav>
        """);

    private static Html RenderTab(string name, string side, FamilyLine? line, bool isCurrent) => Html.Of($"""
        <li><a class="{PageLayout.LineClass(line)}" href="{PageLayout.HomePath}?side={side}"{(isCurrent ? Html.Of($" aria-current=\"page\"") : Html.Empty)}>{name}</a></li>

        """);
}
