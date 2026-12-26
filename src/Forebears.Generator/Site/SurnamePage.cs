using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>Everyone with one surname. The styles hide those who are not on the reader's side.</summary>
public static class SurnamePage
{
    public static Html Render(PublishedSurname surname, PublishedSite site) => PageLayout.Render(site, surname.Page.Title, line: null, PageParts.PathToRoot, Html.Of($"""
        <main class="plain-page" id="content">
        <h1>{surname.Page.Title}</h1>
        {PageLayout.ForEachSide(site, (line, audience) => Html.Of($"""
        <p class="for-side" data-for="{audience}">{Describe(surname, line)}</p>

        """))}
        <ul class="relatives link-list people-list" data-branches="{surname.Branches}">
        {Html.Each(surname.People, person => Html.Of($"""
        <li data-branches="{person.Branches}">{PageParts.RenderPersonLink(person)}{PageParts.RenderPersonDetails(person, namesLine: true)}</li>

        """))}
        </ul>
        {Html.Each(site.Branches.Where(branch => surname.CountPeople(branch.Line.Number) < surname.People.Count), branch => Html.Of($"""
        <p class="more show-others for-side" data-for="{branch.Line.Number}">{DescribeOthers(surname, branch.Line)} <a href="{Path.GetFileName(surname.Page.Path)}?others">Show everyone on this page</a></p>

        """))}
        <p class="more"><a href="{PageParts.PathToRoot}{PageLayout.SurnameListPath}">All surnames</a></p>
        {PageParts.RenderCorrection(site, surname.Page.Title)}
        </main>
        """));

    private static string Describe(PublishedSurname surname, FamilyLine? line) =>
        surname.CountPeople(line?.Number) is var count && line is null ? PageLayout.CountPeople(count)
        : count == 0 ? $"Nobody in the {line!.Name}"
        : $"{PageLayout.CountPeople(count)} in the {line!.Name}";

    private static string DescribeOthers(PublishedSurname surname, FamilyLine line)
    {
        var countOnSide = surname.CountPeople(line.Number);
        var countOutside = surname.People.Count - countOnSide;
        return $"There {(countOutside == 1 ? "is" : "are")} {countOutside}{(countOnSide == 0 ? "" : " more")} in other parts of the family.";
    }
}
