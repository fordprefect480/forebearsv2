using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>Every surname from A to Z. The styles hide those with nobody on the reader's side.</summary>
public static class SurnameListPage
{
    /// <summary>A shorter list is quick to read without links to each letter.</summary>
    private const int FewestLettersToLink = 8;

    public static Html Render(PublishedSite site) => Render(site, site.Surnames
        .GroupBy(surname => surname.Name is null ? "No surname" : surname.Letter)
        .OrderBy(group => group.Key.Length)
        .Select(group => new LetterGroup(group.Key, group.ToList()))
        .ToList());

    private static Html Render(PublishedSite site, IReadOnlyList<LetterGroup> letters) => PageLayout.Render(site, "Surnames", line: null, PageParts.PathToRoot, Html.Of($"""
        <main class="plain-page" id="content">
        <h1>Surnames</h1>
        {PageLayout.ForEachSide(site, (line, audience) => Html.Of($"""
        <p class="for-side" data-for="{audience}">{Describe(site.Surnames.Count(surname => surname.Name is not null && surname.CountPeople(line?.Number) > 0), line)}</p>

        """))}
        {(letters.Count > FewestLettersToLink ? Html.Of($"""
        <nav aria-label="Letters"><ul class="letter-links">
        {Html.Each(letters, letter => Html.Of($"""<li data-branches="{letter.Branches}"><a href="#{letter.Id}">{letter.Name}</a></li>"""))}
        </ul></nav>
        """) : Html.Empty)}
        {Html.Each(letters, letter => Html.Of($"""
        <section class="letter" id="{letter.Id}" data-branches="{letter.Branches}">
        <h2>{letter.Name}</h2>
        {RenderList(site, letter.Surnames)}
        {(letters.Count > FewestLettersToLink ? Html.Of($"""<p class="back-to-top"><a href="#content">Back to top</a></p>""") : Html.Empty)}
        </section>

        """))}
        {PageParts.RenderCorrection(site, "Surnames")}
        </main>
        """));

    private static string Describe(int count, FamilyLine? line) =>
        $"{(count switch { 0 => "No surnames", 1 => "1 surname", _ => $"{count} surnames" })} in the {line?.Name ?? "whole family"}";

    private static Html RenderList(PublishedSite site, IEnumerable<PublishedSurname> surnames) => Html.Of($"""
        <ul class="surnames">
        {Html.Each(surnames, surname => Html.Of($"""
        <li data-branches="{surname.Branches}">{PageParts.RenderLink(surname.Page)} {PageLayout.ForEachSide(site, (line, audience) => surname.CountPeople(line?.Number) is > 0 and var count
            ? Html.Of($"""<span class="for-side" data-for="{audience}">{PageLayout.CountPeople(count)}</span>""")
            : Html.Empty)}</li>

        """))}
        </ul>
        """);

    /// <param name="Name">A letter, "Other" or "No surname", which are listed in that order.</param>
    private sealed record LetterGroup(string Name, IReadOnlyList<PublishedSurname> Surnames)
    {
        public string Id => Name.ToLowerInvariant().Replace(' ', '-');

        public BranchNumbers Branches { get; } = BranchNumbers.Combine(Surnames.Select(surname => surname.Branches));
    }
}
