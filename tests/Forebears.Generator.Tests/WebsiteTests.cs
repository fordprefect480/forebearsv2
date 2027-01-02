using System.Text;
using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Builds the whole invented website, then checks the files that would be uploaded.</summary>
public sealed class WebsiteTests : IDisposable
{
    private readonly string outputPath = Path.Combine(Path.GetTempPath(), $"forebears-{Guid.NewGuid():N}");
    private readonly ReportData data = Samples.ReadWebsiteFamily();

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
    [InlineData("31.161803")]
    [InlineData("150.961803")]
    [InlineData("35.271828")]
    [InlineData("150.431828")]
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
    [InlineData("Hidden citation page")]
    [InlineData("Hidden citation memory")]
    [InlineData("Private citation note")]
    [InlineData("Source of the hidden event")]
    [InlineData("Hidden event page")]
    [InlineData("Hidden cottage note")]
    [InlineData("Hidden cottage scan")]
    [InlineData("Hidden rate book memory")]
    [InlineData("O0512")]
    public void Hidden_details_appear_in_no_file(string hiddenText)
    {
        foreach (var file in Directory.EnumerateFiles(outputPath, "*", SearchOption.AllDirectories))
        {
            Assert.False(Path.GetFileName(file).Contains(hiddenText), file);
            Assert.False(File.ReadAllBytes(file).AsSpan().IndexOf(Encoding.UTF8.GetBytes(hiddenText)) >= 0, file);
        }
    }

    [Fact]
    public void Place_pages_have_no_list_of_sections_to_jump_to()
    {
        Assert.NotEmpty(data.Site.Places);
        Assert.All(data.Site.Places, place => Assert.DoesNotContain("aria-label=\"Sections of this page\"", PlacePage.Render(place, data.Site).ToString()));
        Assert.Contains("aria-label=\"Sections of this page\"", ReadPage("I0001"));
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
            // The only photo is of the relative that the page leads on to, who has died.
            var invitation = page.Split("class=\"next-person ");
            Assert.DoesNotContain("<img", invitation[0] + string.Concat(invitation.Skip(1).Select(rest => rest[rest.IndexOf("</a>", StringComparison.Ordinal)..])));
            Assert.DoesNotContain("life-dates", page);
            Assert.DoesNotContain("class=\"tabs\"", page);
            Assert.Equal(1, page.Split("<section").Length - 1);
        });
        // Links from other people's pages must not give a living person's dates either.
        Assert.Contains("""<li><a class="person line-1" href="../people/I0006.html">Frank Ashford</a></li>""", ReadPage("I0001"));
    }

    [Fact]
    public void Only_living_peoples_pages_say_that_details_are_left_out_for_privacy()
    {
        var livingPeople = data.LivingStatuses.Where(entry => entry.Value.IsLiving).Select(entry => entry.Key.GrampsId).ToHashSet();

        Assert.All(data.Site.People, person => Assert.Equal(
            livingPeople.Contains(person.Link.GrampsId),
            ReadPage(person.Link.GrampsId).Contains("class=\"privacy-strip\"")));
    }

    [Fact]
    public void A_living_person_has_no_summary_or_family_strip()
    {
        Assert.All(data.Site.People.Where(person => person.IsTreatedAsLiving), person =>
        {
            Assert.Null(person.Summary);
            Assert.DoesNotContain("class=\"nearest\"", ReadPage(person.Link.GrampsId));
        });
    }

    [Fact]
    public void The_strip_names_a_few_relatives_and_counts_more()
    {
        var page = ReadPage("I0001");

        // William has a photo, and Edith does not.
        Assert.Matches("<a href=\"../people/I0008.html\"><img src=\"[^\"]+\" width=\"\\d+\" height=\"\\d+\" loading=\"lazy\" alt=\"\"><span>William Ashford</span></a>", page);
        Assert.Contains("><span>Edith Moss</span></a>", page);
        Assert.Contains("<a href=\"#family\">15<span", page);
    }

    [Fact]
    public void Only_people_who_have_died_and_have_no_photo_ask_for_one()
    {
        Assert.All(data.Site.People, person => Assert.Equal(
            !person.IsTreatedAsLiving && person.Portrait is null,
            ReadPage(person.Link.GrampsId).Contains("Send a photo")));
    }

    [Fact]
    public void Everyone_who_has_died_and_has_family_has_a_summary() =>
        Assert.All(data.Site.People.Where(person => !person.IsTreatedAsLiving && person.Parents.Count + person.Couples.Count > 0), person => Assert.NotNull(person.Summary));

    [Fact]
    public void Sources_show_one_scan_and_lead_to_the_rest()
    {
        var documents = data.Site.People.SelectMany(person => person.Documents.Select(document => (Page: ReadPage(person.Link.GrampsId), document))).Where(entry => entry.document.Scans.Count > 0).ToList();

        Assert.NotEmpty(documents);
        Assert.All(documents, entry => Assert.Contains(
            entry.document.Scans.Count == 1 ? $"scan-preview\"><a href=\"../{entry.document.Scans[0].PagePath}\"" : $"scan-preview\"><a href=\"../{entry.document.Source.Path}#scans\"",
            entry.Page));
    }

    /// <summary>The name beside the photo is the same link, so the photo's own is only for a mouse or finger.</summary>
    [Fact]
    public void Photos_on_the_home_page_open_the_persons_page()
    {
        var home = HomePage.Render(data.Site).ToString();

        Assert.Matches("<a class=\"life-photo\" href=\"people/I0008.html\" tabindex=\"-1\" aria-hidden=\"true\"><img ", home);
        Assert.DoesNotMatch("</div>\\s*<img ", home);
    }

    [Fact]
    public void Only_allowed_photos_are_copied()
    {
        var files = Directory.EnumerateFiles(Path.Combine(outputPath, "media")).Select(path => Path.GetFileName(path)).ToList();
        Assert.True(files.Remove("O0501-portrait-I0001.jpg"));
        Assert.True(files.Remove("O0501-portrait-I0001-thumbnail.jpg"));
        var originals = files.Where(name => !name.EndsWith("-thumbnail.jpg", StringComparison.Ordinal)).Order().ToList();

        Assert.Equal(["O0501.jpg", "O0502.jpg", "O0503.jpg", "O0505.jpg", "O0506.jpg", "O0507.png", "O0508.png", "O0511.jpg"], originals);
        Assert.Equal(originals.Select(name => $"{Path.GetFileNameWithoutExtension(name)}-thumbnail.jpg"), files.Except(originals).Order());
    }

    [Fact]
    public void Every_face_in_the_tree_is_a_small_copy_that_exists()
    {
        var faces = Regex.Matches(TreeData.Create(data.Site), "\"portrait\":\"([^\"]+)\"").Select(match => match.Groups[1].Value).ToList();

        Assert.Equal(["O0501-portrait-I0001-thumbnail.jpg", "O0505-thumbnail.jpg", "O0506-thumbnail.jpg"], faces.Order());
        Assert.All(faces, face => Assert.True(File.Exists(Path.Combine(outputPath, "media", face))));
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
            foreach (var link in Regex.Matches(html, "(?:href|src)=\"([^\"]+)\"").Select(match => match.Groups[1].Value))
            {
                if (link.StartsWith('#'))
                {
                    Assert.Contains($"id=\"{link[1..]}\"", html);
                }
                else if (Regex.IsMatch(link, "^https?://"))
                {
                    // Pictures, styles and scripts must never come from another site.
                    Assert.Matches($"<a class=\"external[^\"]*\" href=\"{Regex.Escape(link)}\" target=\"_blank\" rel=\"noopener noreferrer\">", html);
                    Assert.DoesNotContain($"src=\"{link}\"", html);
                }
                else if (!link.StartsWith("mailto:"))
                {
                    Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(page)!, link.Split('?', '#')[0])), $"{page}: {link}");
                    if (link.Split("#person=") is [_, var personInTree])
                    {
                        Assert.Contains($"{{\"id\":\"{personInTree.Split('&')[0]}\"", File.ReadAllText(Path.Combine(outputPath, TreePage.DataPath)));
                    }
                    else if (link.Split('#') is [var linkedPage, var part])
                    {
                        Assert.Contains($"id=\"{part}\"", File.ReadAllText(Path.Combine(Path.GetDirectoryName(page)!, linkedPage)));
                    }
                }
            }
        }
    }

    [Fact]
    public void Children_are_grouped_by_couple()
    {
        var william = data.Site.FindPerson("I0008");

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
        Assert.Equal([("Marriage", "9 April 1927"), ("Birth", "1932")], family.Events.Select(familyEvent => (familyEvent.Title, familyEvent.Date)));
        Assert.Equal("Ashford Line", family.Line!.Name);
    }

    [Fact]
    public void A_family_page_opens_with_the_couple_and_their_marriage_between_them()
    {
        var page = ReadFamilyPage("F0006");
        var opening = page[page.IndexOf("family-opening", StringComparison.Ordinal)..page.IndexOf("class=\"children\"", StringComparison.Ordinal)];

        Assert.Contains("<h1 class=\"for-screen-readers\">Arthur Ashford and Beatrice Birch</h1>", opening);
        Assert.Contains("<span class=\"given-names\">Arthur</span> <span class=\"surname\">Ashford</span>", opening);
        Assert.Contains("<span class=\"unbroken\">2 March 1901 –</span> <span class=\"unbroken\">1970</span>", opening);
        Assert.Matches("(?s)Arthur.*Married.*1927.*Wattle Creek,.*Beatrice", opening);
        Assert.Contains("<h3 class=\"event-title\">Married</h3>", page);
        Assert.DoesNotContain("privacy-strip", page);
    }

    [Fact]
    public void A_marriage_has_only_a_clear_year()
    {
        Assert.Equal(new PublishedMarriage("1927", "Wattle Creek, New South Wales, Australia"), data.Site.Families.Single(family => family.GrampsId == "F0006").Marriage);
        Assert.Null(data.Site.Families.Single(family => family.GrampsId == "F0001").Marriage);
        Assert.Equal("about 1927", YearText.FindSingleYear("About 1927"));
        Assert.Null(YearText.FindSingleYear("Between 1925 and 1927"));
    }

    [Theory]
    [InlineData("Arthur James Ashford", "Ashford", "Arthur James", "Ashford", "")]
    [InlineData("Clara Ashford MD, PhD", "Ashford", "Clara", "Ashford", "MD, PhD")]
    [InlineData("Ivy van der Stone", "van der Stone", "Ivy", "van der Stone", "")]
    [InlineData("Ashford Ashford", "Ashford", "Ashford", "Ashford", "")]
    [InlineData("Ashfordson", "Ashford", "", "Ashfordson", "")]
    [InlineData("Beatrice", null, "", "Beatrice", "")]
    public void Names_are_split_around_the_surname(string name, string? recorded, string givenNames, string surname, string letters) =>
        Assert.Equal((givenNames, surname, letters), FamilyPage.SplitName(name, recorded));

    [Fact]
    public void A_long_surname_is_smaller_so_that_it_does_not_break() =>
        Assert.Contains("<span class=\"surname long-surname\">Featherstonehaugh-Cholmondeley</span>", ReadFamilyPage("F0013"));

    [Fact]
    public void Children_who_have_died_have_faces_or_initials_only_if_one_of_them_has_a_portrait()
    {
        var page = ReadFamilyPage("F0001");

        Assert.Contains("<h2>Their 16 children</h2>", page);
        Assert.Contains("<img class=\"face\" src=\"../media/O0501-portrait-I0001.jpg\"", page);
        Assert.Equal(15, page.Split("class=\"face initial\"").Length - 1);
        Assert.DoesNotContain("class=\"face", ReadFamilyPage("F0013"));
    }

    [Fact]
    public void Living_children_have_initials_even_if_nobody_has_a_portrait()
    {
        var site = Samples.ReadWebsiteFamily().Site;
        var children = site.Families.Single(family => family.GrampsId == "F0006").Children;
        Assert.Contains(children, child => site.FindPerson(child.GrampsId).IsTreatedAsLiving);
        Assert.All(children, child => Assert.Null(site.FindPortrait(child)));

        var page = ReadFamilyPage("F0006");

        Assert.Equal(children.Count, page.Split("class=\"face initial\"").Length - 1);
        Assert.DoesNotContain("<img class=\"face\"", page);
    }

    [Fact]
    public void Stepchildren_are_not_called_the_couples_own()
    {
        var page = ReadFamilyPage("F0009");

        Assert.Contains("<h2>Children in this family</h2>", page);
        Assert.Contains("stepchild of Frank Ashford", page);
    }

    [Fact]
    public void A_family_with_a_living_partner_says_why_it_shows_so_little()
    {
        var livingPeople = data.LivingStatuses.Where(entry => entry.Value.IsLiving).Select(entry => entry.Key.GrampsId).ToHashSet();
        Assert.All(data.Site.Families, family =>
        {
            var hasLivingPartner = family.Partners.Any(partner => livingPeople.Contains(partner.GrampsId));
            var page = ReadFamilyPage(family.GrampsId);
            Assert.Equal(hasLivingPartner, page.Contains("class=\"privacy-strip\""));
            if (hasLivingPartner)
            {
                Assert.Null(family.Marriage?.Town);
                Assert.DoesNotContain("partner-photo", page);
            }
        });
    }

    private string ReadFamilyPage(string grampsId) => File.ReadAllText(Path.Combine(outputPath, "families", $"{grampsId}.html"));

    [Fact]
    public void A_family_with_a_living_partner_shows_only_names_and_the_years_of_births_adoptions_and_marriages()
    {
        var family = data.Site.Families.Single(family => family.GrampsId == "F0009");

        Assert.Equal(["stepchild of Frank Ashford", null], family.Children.Select(child => child.Relationship?.Words));
        Assert.All(data.Site.Families.Where(candidate => candidate.Partners.Any(partner => partner.Dates is null)), candidate =>
        {
            Assert.All(candidate.Events, lifeEvent =>
            {
                Assert.Contains(lifeEvent.Title, new[] { "Birth", "Adopted", "Marriage" });
                Assert.Matches(@"^\d{4}$", lifeEvent.Date);
                Assert.Null(lifeEvent.Place);
                Assert.Null(lifeEvent.Description);
                Assert.Empty(lifeEvent.Sources);
            });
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

        Assert.Equal(["Page 1", "Page 3"], newspaper.Mentions.Select(mention => mention.Citation!.Title).Order());
        Assert.Equal(
            ["Arthur Ashford", "Arthur Ashford and Beatrice Birch", "Beatrice Birch"],
            newspaper.Mentions.Single(mention => mention.Citation!.Title == "Page 3").Pages.Select(page => page.Title).Order());
        Assert.Single(newspaper.Notes);
    }

    [Fact]
    public void An_event_shows_its_own_sources_and_groups_citations_of_the_same_source()
    {
        var arthur = data.Site.FindPerson("I0001");

        var occupation = arthur.Events.Single(lifeEvent => lifeEvent.Title == "Occupation");
        var directory = Assert.Single(occupation.Sources);
        Assert.Equal(["Page 88, 1921", "Page 94, 1932"], directory.Citations.Select(PageParts.DescribeCitation));

        Assert.Equal(13, arthur.Events.Single(lifeEvent => lifeEvent.Title == "Death").Sources.Count);
        Assert.Empty(arthur.Events.Single(lifeEvent => lifeEvent.Title == "Travel").Sources);
    }

    [Fact]
    public void An_event_lists_every_source_but_not_its_hidden_details()
    {
        var marriages = new[] { data.Site.FindPerson("I0001").Events, data.Site.FindPerson("I0002").Events, data.Site.Families.Single(family => family.GrampsId == "F0006").Events }
            .Select(events => events.Single(lifeEvent => lifeEvent.Title == "Marriage"));

        Assert.All(marriages, marriage =>
        {
            Assert.Equal(["The Wattle Creek Courier", "St Aidan's Church registers", "Letters to Frank Ashford", "Wedding invitation"], marriage.Sources.Select(source => source.Source.Title));
            var register = Assert.Single(marriage.Sources[1].Citations);
            Assert.Equal("Marriages, entry 17", register.Title);
            Assert.Empty(register.Notes);
            Assert.Equal(("Shown to Frank Ashford", true), (Assert.Single(marriage.Sources[3].Citations).Title, marriage.Sources[3].Citations[0].NamesHiddenPerson));
            Assert.Equal([false, false, true, false], marriage.Sources.Select(source => source.NamesHiddenPerson));
        });
    }

    [Fact]
    public void The_evidence_section_includes_every_events_sources()
    {
        var pages = data.Site.People.Select(person => (person.Events, person.Documents))
            .Concat(data.Site.Families.Select(family => (family.Events, family.Documents)));

        Assert.All(pages, page => Assert.Subset(
            page.Documents.Select(document => document.Source).ToHashSet(),
            page.Events.SelectMany(lifeEvent => lifeEvent.Sources).Select(source => source.Source).ToHashSet()));
    }

    [Fact]
    public void Showing_sources_under_events_adds_no_mentions_to_source_pages()
    {
        var register = data.Site.Sources.Single(source => source.Page.Title == "St Aidan's Church registers");

        Assert.Equal(
            [
                "Baptisms, page 41: Arthur Ashford",
                "Burials, page 63: Arthur Ashford",
                "Marriages, entry 17: Arthur Ashford, Arthur Ashford and Beatrice Birch, Beatrice Birch",
            ],
            register.Mentions.Select(mention => $"{mention.Citation!.Title}: {string.Join(", ", mention.Pages.Select(page => page.Title).Order())}").Order());
    }

    [Fact]
    public void Sources_open_in_place_below_dated_and_undated_events()
    {
        var birth = Assert.Single(ReadPage("I0001").Split("<li class="), item => item.Contains(">Born</h3>"));
        Assert.Contains("""<summary>1 source<span class="for-screen-readers"> for Birth</span></summary>""", birth);
        Assert.Contains("Entry 114, 20 March 1901", birth);
        Assert.Contains("See the citation<", birth);

        var undated = ReadPage("I0003").Split("<ul class=\"undated\">")[1];
        Assert.Contains("""1 source<span class="for-screen-readers"> for Membership</span>""", undated);
        Assert.Contains("13 sources", ReadPage("I0001"));
        Assert.DoesNotContain("event-sources", ReadPage("I0010"));
    }

    [Fact]
    public void A_shared_event_names_everyone_else_oldest_first()
    {
        var census = data.Site.FindPerson("I0001").Events.Single(lifeEvent => lifeEvent.Title == "Census");

        // Harold was born between 1892 and 1896. Edith's birth date is not known, so she comes last.
        Assert.Equal(
            ["William", "Alfred", "Ernest", "Harold", "Florence", "Percy", "Agnes", "Cecil", "Winifred", "Stanley", "Edith"],
            census.SharedWith.Select(person => person.Name.Split(' ')[0]));

        var item = ReadTimelineItem("I0001", "Census");
        Assert.Contains("""<summary>+ 7 more<span class="for-screen-readers"> people for Census</span></summary>""", item);
        Assert.Equal(4, Regex.Count(item.Split("<details")[0], "class=\"person"));
        Assert.Equal(11, Regex.Count(item, "class=\"person"));
    }

    [Fact]
    public void A_place_page_shortens_a_long_list_of_people_but_not_a_couple()
    {
        var town = data.Site.Places.Single(place => place.Name == "Wattle Creek");
        var census = town.Events.Single(placeEvent => placeEvent.Title == "Census");
        Assert.Equal(["William", "Alfred", "Ernest", "Harold"], census.People.Take(4).Select(person => person.Name.Split(' ')[0]));
        Assert.Equal("Edith Moss", census.People[^1].Name);

        var rows = File.ReadAllText(Path.Combine(outputPath, town.Page.Path)).Split("<div class=\"row\">");
        var censusRow = rows.Single(row => row.Contains("<h3>Census</h3>"));
        Assert.Contains("+ 8 more", censusRow);
        Assert.Equal(12, Regex.Count(censusRow, "class=\"person"));

        var cottageRow = rows.Single(row => row.Contains("The cottage behind the workshop"));
        Assert.Matches("Arthur Ashford</a> and <a [^>]*>Beatrice Birch</a></h3>", cottageRow);
        Assert.DoesNotContain("more-people", cottageRow);
    }

    [Theory]
    [InlineData(4, null)]
    [InlineData(5, null)]
    [InlineData(6, "+ 2 more")]
    public void The_link_never_hides_just_one_name(int count, string? expectedLink)
    {
        var people = Enumerable.Range(1, count).Select(number => new PersonLink($"I{number}", $"Person {number}", null, null)).ToList();

        var html = PageParts.RenderNames(people, "Census").ToString();

        Assert.Equal(count, Regex.Count(html, "class=\"person"));
        Assert.Equal(expectedLink is not null, html.Contains("<details>"));
        Assert.Contains(expectedLink ?? "", html);
    }

    [Fact]
    public void Up_to_four_people_are_all_shown()
    {
        var residence = ReadTimelineItem("I0001", "Rooms above the workshop");
        Assert.Equal(4, Regex.Count(residence, "class=\"person"));
        Assert.DoesNotContain("more-people", residence);
        Assert.Contains("Beatrice Birch", ReadTimelineItem("I0001", "Sailed to England to see his uncle"));

        var undated = ReadPage("I0003").Split("<ul class=\"undated\">")[1];
        Assert.Contains("Dorothy Dunmore", undated);
        Assert.DoesNotContain("shared-with", ReadTimelineItem("I0001", "Furniture maker, Ashford &amp; Sons"));
    }

    [Fact]
    public void People_who_are_living_or_private_are_not_counted_at_a_shared_event()
    {
        foreach (var (person, other) in new[] { ("I0001", "Beatrice Birch"), ("I0002", "Arthur Ashford") })
        {
            var cottage = data.Site.FindPerson(person).Events.Single(lifeEvent => lifeEvent.Description == "The cottage behind the workshop");
            Assert.Equal([other], cottage.SharedWith.Select(link => link.Name));
            Assert.Empty(cottage.Notes);
        }

        var town = data.Site.Places.Single(place => place.Name == "Wattle Creek");
        Assert.Equal(["Arthur Ashford", "Beatrice Birch"], town.Events.Single(placeEvent => placeEvent.Description == "The cottage behind the workshop").People.Select(person => person.Name));
        Assert.DoesNotContain(data.Site.FindPerson("I0013").Events, lifeEvent => lifeEvent.Description == "The cottage behind the workshop");

        var report = ReportWriter.WriteReport(data);
        Assert.Contains("- Residence event E0551: ", report);
        Assert.Contains("Samuel Ashford (I0013), whose link to it is private", report);
    }

    [Fact]
    public void Half_siblings_are_grouped_by_their_parents()
    {
        var arthur = data.Site.FindPerson("I0001");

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
        Assert.Contains("More about this family: Frank Ashford and Grace Calder", ReadPage("I0006"));
        Assert.DoesNotContain("families/F0009.html", ReadPage("I0006"));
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

    private string ReadTimelineItem(string pageName, string eventTitle) =>
        ReadPage(pageName).Split("<div class=\"timeline-when\">").First(item => item.Contains($">{eventTitle}</h3>"));

    private string ReadPage(string pageName) => File.ReadAllText(Path.Combine(outputPath, "people", $"{pageName}.html"));
}
