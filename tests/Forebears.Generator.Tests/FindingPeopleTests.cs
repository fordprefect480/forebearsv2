using System.Text.Json;
using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Checks the sides of the family, the home page, the surnames and the search data of the invented website.</summary>
public sealed class FindingPeopleTests
{
    private readonly ReportData data = Samples.ReadWebsiteFamily();

    private PublishedSite Site => data.Site;

    [Fact]
    public void Published_branches_match_the_branch_rules()
    {
        Assert.All(data.Tree.People.Where(person => !person.IsPrivate), person => Assert.Equal(
            data.Memberships[person].AllBranches.Select(branch => branch.DisplayName).Order(),
            Site.FindPerson(person.GrampsId).Link.Branches.ToList().Select(number => data.Settings.Branches[number - 1].DisplayName).Order()));
        Assert.Equal("1 2 3 4", Site.FindPerson("I0005").Link.Branches.ToString());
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
    public void Each_side_s_home_page_opens_with_its_family_name_then_the_search_box()
    {
        var sides = HomePage.Render(Site).ToString().Split("<div class=\"book home for-side").Skip(1).ToList();

        Assert.Equal(5, sides.Count);
        Assert.Matches("<h1>Ashford Family</h1>\\s*<section class=\"find-someone", sides[0]);
        Assert.Matches("<h1>Dunmore Family</h1>\\s*<section class=\"find-someone", sides[3]);
        Assert.Matches("(?s)<h1>Explore the family</h1>\\s*<nav class=\"families.*?</nav>\\s*<section class=\"find-someone", sides[4]);
    }

    [Theory]
    [InlineData("Ashford Line", "Ashford Family")]
    [InlineData("Ashford family", "Ashford Family")]
    [InlineData("Ashford Family", "Ashford Family")]
    [InlineData("Ashford family line", "Ashford Family")]
    [InlineData("Van Berg line", "Van Berg Family")]
    [InlineData("Caroline", "Caroline")]
    [InlineData("Mum’s side", "Mum’s side")]
    public void A_line_s_family_name_comes_from_its_display_name(string displayName, string familyName) =>
        Assert.Equal(familyName, new FamilyLine(1, displayName).FamilyName);

    [Fact]
    public void The_question_names_each_side_but_no_person()
    {
        var question = Regex.Match(HomePage.Render(Site).ToString(), "<ul class=\"side-choices\">.*?</ul>", RegexOptions.Singleline).Value;

        Assert.All(Site.Lines, line => Assert.Contains($"<b>{line.Name}</b>", question));
        Assert.DoesNotContain("Arthur", question);
        Assert.DoesNotContain("<img", question);
    }

    [Fact]
    public void Home_page_surnames_start_with_the_most_common()
    {
        var sides = HomePage.Render(Site).ToString().Split("<div class=\"book home for-side").Skip(1).ToList();

        Assert.All(sides, side =>
        {
            var counts = Regex.Matches(side, "<span>(\\d+) (?:person|people)</span>").Select(match => int.Parse(match.Groups[1].Value)).ToList();
            Assert.NotEmpty(counts);
            Assert.Equal(counts.OrderDescending(), counts);
        });
    }

    [Fact]
    public void Home_page_photos_belong_to_the_side_and_are_not_scans()
    {
        Assert.All(Site.Lines, line => Assert.All(HomePage.ChoosePhotos(Site, line), photo =>
        {
            Assert.False(photo.IsScan);
            Assert.True(photo.Branches!.Value.Contains(line.Number));
        }));
        Assert.NotEmpty(HomePage.ChoosePhotos(Site, Site.Lines[0]));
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
    public void The_note_names_the_side_of_the_page_and_then_the_reader_s()
    {
        var birch = Site.People.First(person => person.Link.Line?.Number == 2 && !person.Link.Branches.Contains(1));
        var noLine = Site.People.First(person => person.Link.Line is null && !person.Link.Branches.Contains(1));

        Assert.Contains("This page is from the Birch Line. The site is showing the Ashford Line.", PersonPage.Render(birch, Site).ToString());
        Assert.Contains("This page is from another part of the family. The site is showing the Ashford Line.", PersonPage.Render(noLine, Site).ToString());
    }

    [Fact]
    public void The_home_page_for_everyone_leads_to_every_family_and_the_others_do_not()
    {
        var families = Regex.Matches(HomePage.Render(Site).ToString(), "<nav class=\"families.*?</nav>", RegexOptions.Singleline);

        var links = Regex.Matches(Assert.Single(families).Value, "href=\"(.*?)\"").Select(link => link.Groups[1].Value);
        Assert.Equal(Site.Lines.Select(line => $"index.html?side={line.Number}"), links);
    }

    [Fact]
    public void Only_the_home_pages_of_families_have_someone_to_meet_and_photos()
    {
        var sides = HomePage.Render(Site).ToString().Split("<div class=\"book home for-side").Skip(1).ToList();

        Assert.Contains("class=\"meet\"", sides[0]);
        Assert.Contains("<h2>Photos</h2>", sides[0]);
        Assert.DoesNotContain("class=\"meet\"", sides[4]);
        Assert.DoesNotContain("<h2>Photos</h2>", sides[4]);
    }

    [Fact]
    public void Each_family_s_home_page_opens_the_tree_on_its_starting_person()
    {
        var sides = HomePage.Render(Site).ToString().Split("<div class=\"book home for-side").Skip(1).ToList();

        var starts = sides.Select(side => Regex.Match(side, "class=\"open-tree\"><a class=\"button\" href=\"tree/index.html#person=(\\w+)&amp;down=0&amp;details=closed\"").Groups[1].Value);
        Assert.Equal(["I0001", "I0002", "I0003", "I0004", ""], starts);
    }

    [Fact]
    public void Only_living_people_can_say_this_is_me_and_their_sides_come_with_it()
    {
        Assert.All(Site.People, person =>
        {
            var page = PersonPage.Render(person, Site).ToString();
            Assert.Equal(person is { IsTreatedAsLiving: true, HasPublicName: true }, page.Contains("id=\"this-is-me\""));
            if (page.Contains("id=\"this-is-me\""))
            {
                Assert.Contains($"data-sides=\"{string.Join(" ", person.Link.Branches.ToList())}\" hidden", page);
            }
        });
        Assert.Contains(Site.People, person => person.IsTreatedAsLiving);
    }

    [Fact]
    public void The_line_above_a_name_links_to_its_home_page()
    {
        var birch = Site.People.First(person => person.Link.Line?.Number == 2);

        Assert.Contains("href=\"../index.html?side=2\">Birch Line</a>", PersonPage.Render(birch, Site).ToString());
    }

    [Fact]
    public void The_pages_for_finding_people_offer_a_correction_link()
    {
        Html[] pages = [HomePage.Render(Site), SurnameListPage.Render(Site), SurnamePage.Render(Site.Surnames[0], Site), SearchPage.Render(Site), TreePage.Render(Site)];

        Assert.All(pages, page => Assert.Contains($"mailto:{data.Settings.CorrectionsEmailAddress}", page.ToString()));
    }

    [Fact]
    public void Showing_others_with_a_surname_does_not_change_the_reader_s_side()
    {
        var calder = SurnamePage.Render(Site.Surnames.Single(surname => surname.Name == "Calder"), Site).ToString();

        Assert.Contains("There are 5 in other parts of the family.", calder);
        Assert.Contains("href=\"calder.html?others\"", calder);
        Assert.DoesNotContain("?side=", calder[calder.IndexOf("<main", StringComparison.Ordinal)..]); // The header's list of sides has such links.
    }

    [Fact]
    public void A_private_starting_person_stops_the_build()
    {
        var settings = data.Settings with { Branches = [data.Settings.Branches[0] with { StartingPersonGrampsId = "I0029" }] };

        var exception = Assert.Throws<UserFacingException>(() => ReportData.Create(data.Tree, settings, Samples.Today));

        Assert.Contains("I0029, is marked private", exception.Message);
    }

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
