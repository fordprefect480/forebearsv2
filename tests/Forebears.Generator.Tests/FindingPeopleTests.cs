using System.Text.Json;
using System.Text.RegularExpressions;
using Forebears.Generator.Gramps;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Settings;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Checks the sides of the family, the home page, the surnames and the search data of the invented website.</summary>
public sealed class FindingPeopleTests
{
    private static readonly SiteSettings Settings = SettingsReader.ReadFile(RepositoryFiles.Find("samples/website-family.settings.json"));

    private readonly ReportData data = ReportData.Create(
        GrampsXmlReader.ReadFile(RepositoryFiles.Find("samples/website-family.gramps")),
        Settings,
        new DateOnly(2026, 1, 1),
        new MediaFolder(RepositoryFiles.Find("samples/media")));

    private PublishedSite Site => data.Site;

    [Fact]
    public void Published_branches_match_the_branch_rules()
    {
        Assert.All(data.Tree.People.Where(person => !person.IsPrivate), person => Assert.Equal(
            data.Memberships[person].AllBranches.Select(branch => branch.DisplayName).Order(),
            FindPerson(person.GrampsId).Link.Branches.ToList().Select(number => Settings.Branches[number - 1].DisplayName).Order()));
        Assert.Equal("1 2 3 4", FindPerson("I0005").Link.Branches.ToString());
    }

    [Fact]
    public void Families_places_and_photos_take_the_branches_of_their_people()
    {
        var family = Site.Families.Single(family => family.GrampsId == "F0006");
        Assert.Equal(BranchNumbers.Combine(family.Partners.Concat(family.Children).Select(person => person.Branches)), family.Branches);

        foreach (var place in Site.Places)
        {
            var within = place.PlacesWithin.Select(link => Site.Places.Single(inner => inner.Page.Path == link.Path).Branches);
            var here = place.Events.SelectMany(placeEvent => placeEvent.People).Select(person => person.Branches);
            Assert.Equal(BranchNumbers.Combine(within.Concat(here)), place.Branches);
        }

        var wedding = Site.ImagePages.Single(page => page.Image.FileName == "O0503.jpg");
        Assert.True(wedding.Branches!.Value.Contains(1) && wedding.Branches.Value.Contains(2));
    }

    [Fact]
    public void Everyone_with_a_public_name_is_under_exactly_one_surname()
    {
        var listed = Site.Surnames.SelectMany(surname => surname.People).Select(person => person.GrampsId).Order();

        Assert.Equal(Site.People.Where(person => person.HasPublicName).Select(person => person.Link.GrampsId).Order(), listed);
        Assert.All(Site.Surnames.Where(surname => surname.Name is not null), surname =>
            Assert.All(surname.People, person => Assert.Contains(surname.Name!, person.Name, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void Surnames_are_grouped_and_ordered_without_regard_to_capitals_or_accents()
    {
        var surnames = PublishedSurname.GroupPeople(
            new[] { "Zola", "Élan", "ELAN", "Élan", "van Berg", "Évans", null, "王", "Index" }.Select((surname, index) => CreatePerson(index, surname)));

        Assert.Equal(["ELAN", "Élan", "Évans", "Index", "van Berg", "Zola", "王", null], surnames.Select(surname => surname.Name));
        Assert.Equal(["E", "E", "E", "I", "V", "Z", "Other", "Other"], surnames.Select(surname => surname.Letter));
        Assert.Equal(surnames.Count, surnames.Select(surname => surname.Page.Path).Distinct().Count());
        Assert.DoesNotContain("surnames/index.html", surnames.Select(surname => surname.Page.Path));
        Assert.Equal(2, surnames.Single(surname => surname.Name == "Élan").People.Count);
    }

    [Fact]
    public void People_whose_names_are_private_are_not_listed()
    {
        Assert.Empty(PublishedSurname.GroupPeople([CreatePerson(1, null) with { HasPublicName = false }]));
    }

    [Fact]
    public void Living_people_have_only_a_name_line_branches_and_page_in_the_search_data()
    {
        var livingPages = data.LivingPeople.Select(person => PageName.ForPerson(person.GrampsId)).ToHashSet();
        var entries = ReadSearchData().GetProperty("people").EnumerateArray()
            .Where(entry => livingPages.Contains(entry.GetProperty("page").GetString()!)).ToList();

        Assert.Equal(12, entries.Count);
        Assert.All(entries, entry => Assert.Empty(entry.EnumerateObject().Select(property => property.Name).Except(["name", "line", "branches", "page"])));
    }

    [Fact]
    public void Other_names_of_people_who_have_died_are_in_the_search_data()
    {
        var beatrice = ReadSearchData().GetProperty("people").EnumerateArray().Single(entry => entry.GetProperty("page").GetString() == "people/I0002.html");

        Assert.Equal(["Beatrice Ashford", "Trixie"], beatrice.GetProperty("otherNames").EnumerateArray().Select(name => name.GetString()));
    }

    [Fact]
    public void The_home_page_opens_each_side_with_its_grandparent()
    {
        var sides = HomePage.Render(Site).ToString().Split("<div class=\"book home for-side").Skip(1).ToList();

        Assert.Equal(5, sides.Count);
        Assert.Contains("Read about Arthur Ashford", sides[0]);
        Assert.DoesNotContain("Alfred Ashford", sides[0]);
        Assert.Contains("Read about Dorothy Dunmore", sides[3]);
        Assert.All(Site.Branches, branch => Assert.Contains($"{branch.StartingPerson.Link.Page.Path}\">{branch.StartingPerson.Link.Name}</a>", sides[4]));
    }

    [Fact]
    public void A_living_grandparent_shows_only_a_name_and_family()
    {
        var emma = FindPerson("I0005");
        var site = Site with { Branches = [Site.Branches[0] with { StartingPerson = emma }] };
        var start = Regex.Match(HomePage.Render(site).ToString(), "<section class=\"starting-person\">.*?</section>", RegexOptions.Singleline).Value;

        Assert.Contains("Open the page of Emma Ashford", start);
        Assert.DoesNotContain("life-dates", start);
        Assert.DoesNotContain("<img", start);
    }

    [Fact]
    public void Home_page_photos_belong_to_the_side_and_are_not_scans()
    {
        Assert.All(Site.Branches, branch => Assert.All(HomePage.ChoosePhotos(Site, branch), photo =>
        {
            Assert.False(photo.IsScan);
            Assert.True(photo.Branches!.Value.Contains(branch.Line.Number));
            Assert.NotEqual(branch.StartingPerson.Portrait, photo.Image);
        }));
        Assert.NotEmpty(HomePage.ChoosePhotos(Site, Site.Branches[0]));
    }

    [Fact]
    public void Pages_have_a_note_for_each_side_they_are_not_part_of()
    {
        foreach (var person in Site.People)
        {
            var notes = Regex.Matches(PersonPage.Render(person, Site).ToString(), "outside-note for-side\" data-for=\"(\\d)\"").Select(match => int.Parse(match.Groups[1].Value));
            Assert.Equal(Enumerable.Range(1, 4).Except(person.Link.Branches.ToList()), notes);
        }

        Assert.All(Site.Sources, source => Assert.DoesNotContain("outside-note", SourcePage.Render(source, Site).ToString()));
    }

    [Fact]
    public void The_pages_for_finding_people_offer_a_correction_link()
    {
        Html[] pages = [HomePage.Render(Site), SurnameListPage.Render(Site), SurnamePage.Render(Site.Surnames[0], Site), SearchPage.Render(Site)];

        Assert.All(pages, page => Assert.Contains($"mailto:{Settings.CorrectionsEmailAddress}", page.ToString()));
    }

    [Fact]
    public void Showing_others_with_a_surname_does_not_change_the_reader_s_side()
    {
        var calder = SurnamePage.Render(Site.Surnames.Single(surname => surname.Name == "Calder"), Site).ToString();

        Assert.Contains("There are 5 in other parts of the family.", calder);
        Assert.Contains("href=\"calder.html?others\"", calder);
        Assert.DoesNotContain("?side=", calder);
    }

    [Fact]
    public void A_private_starting_person_stops_the_build()
    {
        var settings = Settings with { Branches = [Settings.Branches[0] with { StartingPersonGrampsId = "I0029" }] };

        var exception = Assert.Throws<UserFacingException>(() => ReportData.Create(data.Tree, settings, new DateOnly(2026, 1, 1)));

        Assert.Contains("I0029, is marked private", exception.Message);
    }

    private PublishedPerson FindPerson(string grampsId) => Site.People.Single(person => person.Link.GrampsId == grampsId);

    private JsonElement ReadSearchData()
    {
        var script = SearchData.Create(Site);
        return JsonDocument.Parse(script["const searchData = ".Length..].TrimEnd().TrimEnd(';')).RootElement;
    }

    private static PublishedPerson CreatePerson(int number, string? surname) => new()
    {
        Link = new PersonLink($"I{number}", $"Person {number} {surname}", null, null),
        Surname = surname,
        HasPublicName = true,
        Parents = [],
        ParentFamilies = [],
        Couples = [],
        Siblings = [],
        HalfSiblings = [],
    };
}
