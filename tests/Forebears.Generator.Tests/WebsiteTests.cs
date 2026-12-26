using System.Text;
using Forebears.Generator.Gramps;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Settings;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Builds the whole invented website, then checks the files that would be uploaded.</summary>
public sealed class WebsiteTests : IDisposable
{
    private readonly string outputPath = Path.Combine(Path.GetTempPath(), $"forebears-{Guid.NewGuid():N}");
    private readonly ReportData data = ReportData.Create(
        GrampsXmlReader.ReadFile(RepositoryFiles.Find("samples/website-family.gramps")),
        SettingsReader.ReadFile(RepositoryFiles.Find("samples/website-family.settings.json")),
        new DateOnly(2026, 1, 1),
        new MediaFolder(RepositoryFiles.Find("samples/media")));

    public WebsiteTests() => SiteWriter.Write(data.Site, outputPath);

    public void Dispose() => Directory.Delete(outputPath, recursive: true);

    [Theory]
    [InlineData("Ruth")]
    [InlineData("I0029")]
    [InlineData("Private note text")]
    [InlineData("Hidden Ceremony")]
    [InlineData("Private event description")]
    [InlineData("Secret Hideaway")]
    [InlineData("Confidential family letters")]
    [InlineData("Hidden letter reference")]
    [InlineData("Living memory detail")]
    [InlineData("Living note about him")]
    [InlineData("Frank living occupation")]
    [InlineData("Hidden wedding")]
    [InlineData("Emma at school")]
    [InlineData("Emma living residence")]
    [InlineData("Living Only Town")]
    [InlineData("Living Only Source")]
    [InlineData("Living Only Page")]
    [InlineData("Family picnic")]
    [InlineData("Household list, 1943")]
    [InlineData("14 July 1965")]
    [InlineData("HiddenCameraName")]
    [InlineData("Hidden Alias")]
    [InlineData("Concealed")]
    [InlineData("concealed")]
    [InlineData("Living nickname")]
    [InlineData("Livingmarriedname")]
    [InlineData("livingmarriedname")]
    [InlineData("/Users/invented")]
    public void Hidden_details_appear_in_no_file(string hiddenText)
    {
        foreach (var file in Directory.EnumerateFiles(outputPath, "*", SearchOption.AllDirectories))
        {
            Assert.False(Path.GetFileName(file).Contains(hiddenText), file);
            Assert.False(File.ReadAllBytes(file).AsSpan().IndexOf(Encoding.UTF8.GetBytes(hiddenText)) >= 0, file);
        }
    }

    [Fact]
    public void Living_people_have_only_a_name_line_and_family()
    {
        var livingPeople = data.LivingStatuses.Where(entry => entry.Value.IsLiving).Select(entry => entry.Key.GrampsId).ToHashSet();
        var pages = data.Site.People.Where(person => livingPeople.Contains(person.Link.GrampsId)).ToList();

        Assert.Equal(12, pages.Count);
        Assert.All(pages, person =>
        {
            var page = ReadPage(person.Link.GrampsId);
            Assert.Null(person.Link.Dates);
            Assert.DoesNotContain("<img", page);
            Assert.DoesNotContain("life-dates", page);
            Assert.DoesNotContain("class=\"tabs\"", page);
            Assert.Equal(1, page.Split("<section").Length - 1);
        });
        // Links from other people's pages must not give a living person's dates either.
        Assert.Contains("""<li><a class="person line-1" href="../people/I0006.html">Frank Ashford</a></li>""", ReadPage("I0001"));
    }

    [Fact]
    public void Only_allowed_photos_are_copied()
    {
        var files = Directory.EnumerateFiles(Path.Combine(outputPath, "media")).Select(Path.GetFileName).Order();

        Assert.Equal(["O0501.jpg", "O0502.jpg", "O0503.jpg", "O0505.jpg", "O0506.jpg", "O0507.png", "O0508.png", "O0511.jpg"], files);
    }

    [Fact]
    public void Everything_left_out_is_reported()
    {
        var report = ReportWriter.WriteReport(data);

        Assert.Contains("- O0504 \"Family picnic with everyone\": linked to Frank Ashford (I0006)", report);
        Assert.Contains("- O0509 \"Household list, 1943\"", report);
        Assert.Contains("- Note N0504: it names Frank Ashford (I0006)", report);
    }

    [Fact]
    public void Every_link_and_picture_leads_to_a_file()
    {
        foreach (var page in Directory.EnumerateFiles(outputPath, "*.html", SearchOption.AllDirectories))
        {
            var html = File.ReadAllText(page);
            foreach (var link in System.Text.RegularExpressions.Regex.Matches(html, "(?:href|src)=\"([^\"]+)\"").Select(match => match.Groups[1].Value))
            {
                if (link.StartsWith('#'))
                {
                    Assert.Contains($"id=\"{link[1..]}\"", html);
                }
                else if (!link.StartsWith("mailto:"))
                {
                    Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(page)!, link.Split('?')[0])), $"{page}: {link}");
                }
            }
        }
    }

    [Fact]
    public void Children_are_grouped_by_couple()
    {
        var william = data.Site.People.Single(person => person.Link.GrampsId == "I0008");

        Assert.Equal([16, 2, 1], william.Couples.Select(couple => couple.Children.Count));
        Assert.Equal("Edith Moss", william.Couples[0].Partner!.Name);
        Assert.Null(william.Couples[2].Partner);

        var groups = ReadPage("I0008").Split("<div class=\"family-group\">").Skip(1).ToList();
        Assert.Equal(3, groups.Count);
        Assert.Contains("Edith Moss", groups[0]);
        Assert.Contains("Nora Ashford", groups[0]);
        Assert.DoesNotContain("Reginald Ashford", groups[0]);
        Assert.Contains("Reginald Ashford", groups[1]);
        Assert.Contains("Other child", groups[2]);
    }

    [Fact]
    public void A_family_page_shows_the_couple_their_children_and_their_marriage()
    {
        var family = data.Site.Families.Single(family => family.GrampsId == "F0006");

        Assert.Equal("Arthur Ashford and Beatrice Birch", family.Page.Title);
        Assert.Equal(["Frank Ashford"], family.Children.Select(child => child.Name));
        Assert.Equal(["Marriage"], family.Events.Select(familyEvent => familyEvent.Title));
        Assert.Equal("Ashford Line", family.Line!.Name);
    }

    [Fact]
    public void A_family_with_a_living_partner_shows_only_names()
    {
        var family = data.Site.Families.Single(family => family.GrampsId == "F0009");

        Assert.Equal(["stepchild of Frank Ashford", null], family.Children.Select(child => child.Relationship));
        Assert.All(data.Site.Families.Where(candidate => candidate.Partners.Any(partner => partner.Dates is null)), candidate =>
        {
            Assert.Empty(candidate.Events);
            Assert.Empty(candidate.Photos);
            Assert.Empty(candidate.Notes);
            Assert.Empty(candidate.Documents);
        });
    }

    [Fact]
    public void A_place_page_lists_a_marriage_once_with_both_partners()
    {
        var church = data.Site.Places.Single(place => place.Name == "St Aidan's Church");

        Assert.Equal(["Baptism", "Marriage", "Burial"], church.Events.Select(placeEvent => placeEvent.Title));
        Assert.Equal(["Arthur Ashford", "Beatrice Birch"], church.Events[1].People.Select(person => person.Name));
        Assert.Equal(["Wattle Creek", "New South Wales, Australia"], church.EnclosedBy.Select(place => place.Title));
        Assert.Single(church.Photos);
    }

    [Fact]
    public void A_source_page_lists_each_part_once_with_everyone_it_mentions()
    {
        var newspaper = data.Site.Sources.Single(source => source.Page.Title == "The Wattle Creek Courier");

        Assert.Equal(["Page 1", "Page 3"], newspaper.Mentions.Select(mention => mention.Citation!.Page).Order());
        Assert.Equal(
            ["Arthur Ashford", "Arthur Ashford and Beatrice Birch", "Beatrice Birch"],
            newspaper.Mentions.Single(mention => mention.Citation!.Page == "Page 3").Pages.Select(page => page.Title).Order());
        Assert.Single(newspaper.Notes);
    }

    [Fact]
    public void Half_siblings_are_grouped_by_their_parents()
    {
        var arthur = data.Site.People.Single(person => person.Link.GrampsId == "I0001");

        Assert.Equal(15, arthur.Siblings.Count);
        Assert.Equal(
            [
                "William Ashford and Wilhelmina Alexandrina Constance Featherstonehaugh-Cholmondeley: Reginald Ashford, Constance Ashford",
                "William Ashford: Bartholomew Ashford-Featherstonehaugh",
            ],
            arthur.HalfSiblings.Select(group => $"{group.Parents}: {string.Join(", ", group.People.Select(person => person.Name))}"));
    }

    [Fact]
    public void Each_published_image_has_a_page_with_links_back()
    {
        Assert.Equal(data.Site.Images.Count, data.Site.ImagePages.Count);

        var will = data.Site.ImagePages.Single(image => image.Title == "Page 1 of the will");
        Assert.True(will.IsScan);
        Assert.Equal(["Arthur Ashford", "Will of Arthur Ashford"], will.UsedOn.Select(page => page.Title));
    }

    [Fact]
    public void Family_pages_are_linked_only_when_they_show_more_than_names()
    {
        Assert.Contains("More about this family: Arthur Ashford and Beatrice Birch", ReadPage("I0001"));
        Assert.DoesNotContain("More about this family", ReadPage("I0006").Replace("More about this family: Arthur Ashford and Beatrice Birch\">More about this family", ""));
    }

    [Fact]
    public void Building_again_removes_old_pages_but_never_someone_elses_files()
    {
        var oldPage = Path.Combine(outputPath, "people", "OLD.html");
        File.WriteAllText(oldPage, "");
        SiteWriter.Write(data.Site, outputPath);
        Assert.False(File.Exists(oldPage));

        File.Delete(Path.Combine(outputPath, ".made-by-forebears"));
        Assert.Throws<UserFacingException>(() => SiteWriter.Write(data.Site, outputPath));
        Assert.True(File.Exists(Path.Combine(outputPath, "people", "I0001.html")));
    }

    private string ReadPage(string pageName) => File.ReadAllText(Path.Combine(outputPath, "people", $"{pageName}.html"));
}
