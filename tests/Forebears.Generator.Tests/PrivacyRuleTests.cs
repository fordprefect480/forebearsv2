using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Each test is one way a hidden detail could reach the website.</summary>
public class PrivacyRuleTests
{
    private const string DeadPerson = """
        <person handle="_dead" id="I1"><gender>M</gender><name type="Birth Name"><first>Dan</first><surname>Dead</surname></name>
        <eventref hlink="_death" role="Primary"/>{0}</person>
        """;

    private const string LivingPerson = """
        <person handle="_live" id="I2"><gender>F</gender>
        <name type="Birth Name"><first>Zoë Anne</first><call>Zoë</call><surname>Quick</surname></name>
        <name alt="1" type="Married Name"><first>Zoë</first><surname>Dead</surname></name>{0}</person>
        """;

    [Theory]
    [InlineData("I met Zoe Quick there.")]
    [InlineData("ZOË ANNE QUICK")]
    [InlineData("Zoë Dead's house")]
    [InlineData("Quick, Zoë (1990)")]
    [InlineData("Zoë\nQuick")]
    public void Notes_naming_a_living_person_are_left_out(string text)
    {
        var site = Build(person: """<noteref hlink="_n"/>""", other: Note(text));

        Assert.Empty(Dead(site).Notes);
        Assert.Single(site.Withheld);
    }

    [Theory]
    [InlineData("Quickly, Zoë left.")]
    [InlineData("Dan Dead was a baker.")]
    public void Other_notes_are_kept(string text)
    {
        var site = Build(person: """<noteref hlink="_n"/>""", other: Note(text));

        Assert.Equal([text], Dead(site).Notes.Select(note => note.Text));
    }

    /// <summary>Zoë Quick is living. Zoë Mary Quick and Anna Zoë Quick have died.</summary>
    [Theory]
    [InlineData("Quick, Zoë Mary", true)]
    [InlineData("The will of Zoe Mary Quick", true)]
    [InlineData("Anna Zoë Quick's ring", true)]
    [InlineData("Zoë Quick", false)]
    [InlineData("Zoë Quick and Beth Moss", false)]
    [InlineData("Zoë Anne Quick", false)]
    [InlineData("Zoë Mary Quick with Zoë Quick", false)]
    [InlineData("Zoë Quick, daughter of Zoë Mary Quick", false)]
    public void A_name_within_the_longer_name_of_someone_who_has_died_is_not_a_living_persons(string text, bool isShown)
    {
        var site = BuildWithNamesakes(text);

        Assert.Equal(isShown ? [text] : [], Dead(site).Notes.Select(note => note.Text));
        Assert.Equal(isShown ? 1 : 0, site.Images.Count);
    }

    [Theory]
    [InlineData("priv=\"1\"", "<eventref hlink=\"_death\" role=\"Primary\"/>")]
    [InlineData("", "")]
    public void The_longer_name_of_someone_private_or_living_does_not_make_text_safe(string privacy, string death)
    {
        var site = BuildWithNamesakes("Quick, Zoë Mary", privacy, death);

        Assert.Empty(Dead(site).Notes);
        Assert.Empty(site.Images);
    }

    private static PublishedSite BuildWithNamesakes(string text, string privacy = "", string death = "<eventref hlink=\"_death\" role=\"Primary\"/>") => Build(
        person: """<objref hlink="_o"/><noteref hlink="_n"/>""",
        people: $"""
            <person handle="_mary" id="I8" {privacy}><gender>F</gender><name type="Birth Name"><first>Zoë Mary</first><surname>Quick</surname></name>{death}</person>
            <person handle="_anna" id="I9"><gender>F</gender><name type="Birth Name"><first>Anna Zoë</first><surname>Quick</surname></name><eventref hlink="_death" role="Primary"/></person>
            """,
        other: $"""<objects><object handle="_o" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="{text}"/></object></objects>{Note(text)}""");

    [Fact]
    public void A_marriage_to_a_living_person_is_left_out_and_reported()
    {
        var site = Build(
            events: """<event handle="_m" id="E2"><type>Marriage</type><dateval val="1980"/></event>""",
            family: """<eventref hlink="_m" role="Family"/>""");

        Assert.Equal(["Death"], Dead(site).Events.Select(lifeEvent => lifeEvent.Title));
        Assert.Contains(site.Withheld, item => item.Kind == WithheldKind.SharedEvent && item.Item.Contains("E2"));
        Assert.Equal("Zoë Anne Quick", Dead(site).Couples.Single().Partner!.Name);
    }

    /// <summary>An age with an exact date would give away the hidden birthday or birth year.</summary>
    [Theory]
    [InlineData("", 40)]
    [InlineData("priv=\"1\"", null)]
    public void Ages_are_shown_only_if_the_birth_date_is(string privacy, int? expected)
    {
        var site = Build(
            person: """<eventref hlink="_birth" role="Primary"/>""",
            events: $"""<event handle="_birth" id="E3" {privacy}><type>Birth</type><dateval val="1950"/></event>""");

        Assert.Equal(expected, Dead(site).Events.Single(lifeEvent => lifeEvent.Title == "Death").Age);
    }

    [Fact]
    public void Events_after_a_death_come_off_the_line()
    {
        var site = Build(
            person: """<eventref hlink="_notice" role="Primary"/><eventref hlink="_trip" role="Primary"/>""",
            events: """
                <event handle="_notice" id="E4"><type>Obituary</type><dateval val="1991"/></event>
                <event handle="_trip" id="E5"><type>Trip</type><dateval val="1980"/></event>
                """);

        Assert.Equal(
            [("Trip", false), ("Death", false), ("Obituary", true)],
            Dead(site).Events.Select(lifeEvent => (lifeEvent.Title, lifeEvent.IsAfterDeath)));
    }

    /// <summary>The page never names the living person, so an ancestor's own event stays. Its photos may show them, so they go.</summary>
    [Theory]
    [InlineData("Primary")]
    [InlineData("Witness")]
    public void An_event_shared_with_a_living_person_stays_without_its_photos(string role)
    {
        var site = Build(
            events: """<event handle="_c" id="E2"><type>Census</type><dateval val="1980"/><objref hlink="_o"/></event>""",
            person: """<eventref hlink="_c" role="Primary"/>""",
            living: $"""<eventref hlink="_c" role="{role}"/>""",
            other: """<objects><object handle="_o" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="Scan"/></object></objects>""");

        Assert.Equal(["Census", "Death"], Dead(site).Events.Select(lifeEvent => lifeEvent.Title));
        Assert.Empty(Dead(site).Events[0].SharedWith);
        Assert.Empty(Dead(site).Events[0].Photos);
        Assert.Empty(site.FindPerson("I2").Events);
        Assert.Empty(site.Images);
    }

    [Theory]
    [InlineData("living", "", "I2")]
    [InlineData("private", "", "I5")]
    [InlineData("private link", "", "I4")]
    public void Someone_hidden_at_a_shared_event_is_never_named_or_counted(string hidden, string description, string hiddenId)
    {
        var (shown, unshared) = (BuildHousehold(hidden, description), BuildHousehold("nobody", description));

        foreach (var site in new[] { shown, unshared })
        {
            var census = Assert.Single(Dead(site).Events, lifeEvent => lifeEvent.Title == "Census");
            Assert.Equal(["Amy Dead"], census.SharedWith.Select(person => person.Name));
            Assert.Equal(["Dan Dead"], Assert.Single(site.FindPerson("I3").Events, lifeEvent => lifeEvent.Title == "Census").SharedWith.Select(person => person.Name));
            Assert.Equal(["Dan Dead", "Amy Dead"], Assert.Single(Assert.Single(site.Places).Events).People.Select(person => person.Name));
            Assert.DoesNotContain(site.People, person => person.Link.GrampsId == hiddenId && person.Events.Any(lifeEvent => lifeEvent.Title == "Census"));
            Assert.Equal(["Dan Dead", "Amy Dead"], Assert.Single(Assert.Single(site.Sources).Mentions).Pages.Select(page => page.Title));
        }

        // Apart from the notes and scans, the page is the same as if they had not been there.
        Assert.Equal(RenderCensus(unshared).Replace("""<div class="note">Seven at the table.</div>""", ""), RenderCensus(shown));
        Assert.Empty(shown.Images);
        Assert.Single(unshared.Images);

        // Line breaks are left out, because they differ and nobody sees them.
        static string RenderCensus(PublishedSite site)
        {
            var html = PageParts.RenderTimeline(Dead(site).Events.Where(lifeEvent => lifeEvent.Title == "Census").ToList()).ToString();
            return Regex.Replace(Regex.Replace(html, """<p class="scan-preview">.*?</p>""", "", RegexOptions.Singleline), @"\s*\n\s*", "");
        }
    }

    [Fact]
    public void The_report_says_who_was_left_unnamed_and_quotes_what_is_still_shown()
    {
        var item = Assert.Single(BuildHousehold("living", "Household of three").Withheld, item => item.Kind == WithheldKind.UnnamedAtSharedEvent);

        Assert.Equal("Census event E2", item.Item);
        Assert.Contains("Zoë Anne Quick (I2), who is treated as living", item.Reason);
        Assert.Contains("\"Household of three\"", item.Reason);
        Assert.Contains("\"Folio 3\"", item.Reason);
        Assert.DoesNotContain(BuildHousehold("nobody", "").Withheld, item => item.Kind == WithheldKind.UnnamedAtSharedEvent);
    }

    [Fact]
    public void A_shared_events_description_is_still_checked_for_hidden_names()
    {
        var site = BuildHousehold("living", "With Zoe Quick");

        Assert.Null(Dead(site).Events[0].Description);
        Assert.Null(Assert.Single(Assert.Single(site.Places).Events).Description);
        Assert.DoesNotContain("Quick", Assert.Single(site.Withheld, item => item.Kind == WithheldKind.UnnamedAtSharedEvent).Reason.Split("still shown")[^1]);
    }

    /// <summary>Its date could be the living person's own birthday or wedding day.</summary>
    [Theory]
    [InlineData("Birth")]
    [InlineData("Baptism")]
    [InlineData("Marriage")]
    [InlineData("Divorce Filing")]
    public void A_birth_or_marriage_shared_with_a_living_person_is_left_out(string type)
    {
        var site = Build(
            events: $"""<event handle="_c" id="E2"><type>{type}</type><dateval val="1980"/></event>""",
            person: """<eventref hlink="_c" role="Primary"/>""",
            living: """<eventref hlink="_c" role="Primary"/>""");

        Assert.Equal(["Death"], Dead(site).Events.Select(lifeEvent => lifeEvent.Title));
        Assert.Contains(site.Withheld, item => item.Kind == WithheldKind.SharedEvent && item.Item.Contains("E2"));
    }

    [Fact]
    public void A_shared_event_also_recorded_on_a_family_with_a_living_partner_is_left_out()
    {
        var site = Build(
            events: """<event handle="_c" id="E2"><type>Residence</type><dateval val="1980"/></event>""",
            person: """<eventref hlink="_c" role="Primary"/>""",
            living: """<eventref hlink="_c" role="Primary"/>""",
            family: """<eventref hlink="_c" role="Family"/>""");

        Assert.Equal(["Death"], Dead(site).Events.Select(lifeEvent => lifeEvent.Title));
    }

    [Theory]
    [InlineData("priv=\"1\"", "")]
    [InlineData("", "priv=\"1\"")]
    public void A_private_event_or_a_private_link_to_it_stays_off_the_persons_own_page(string eventPrivacy, string linkPrivacy)
    {
        var site = Build(
            events: $"""<event handle="_c" id="E2" {eventPrivacy}><type>Census</type><dateval val="1911"/></event><event handle="_d3" id="E3"><type>Death</type></event>""",
            person: $"""<eventref hlink="_c" role="Primary" {linkPrivacy}/>""",
            people: """<person handle="_amy" id="I3"><gender>F</gender><name type="Birth Name"><first>Amy</first><surname>Dead</surname></name><eventref hlink="_d3" role="Primary"/><eventref hlink="_c" role="Primary"/></person>""");

        Assert.Equal(["Death"], Dead(site).Events.Select(lifeEvent => lifeEvent.Title));
        Assert.All(site.FindPerson("I3").Events, lifeEvent => Assert.Empty(lifeEvent.SharedWith));
    }

    /// <summary>Witnesses are not named.</summary>
    [Fact]
    public void Only_main_participants_are_named()
    {
        var site = Build(
            events: """<event handle="_c" id="E2"><type>Census</type><dateval val="1911"/></event><event handle="_d3" id="E3"><type>Death</type></event>""",
            person: """<eventref hlink="_c" role="Primary"/>""",
            people: """<person handle="_amy" id="I3"><gender>F</gender><name type="Birth Name"><first>Amy</first><surname>Dead</surname></name><eventref hlink="_d3" role="Primary"/><eventref hlink="_c" role="Witness"/></person>""");

        Assert.Empty(Dead(site).Events[0].SharedWith);
    }

    [Fact]
    public void A_scan_cited_for_a_living_persons_attribute_is_left_out()
    {
        const string citation = """<citations><citation handle="_c" id="C1"><page>P</page><objref hlink="_o"/><sourceref hlink="_s"/></citation></citations><sources><source handle="_s" id="S1"><stitle>Census</stitle></source></sources>""";
        const string scan = """<objects><object handle="_o" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="Scan"/></object></objects>""";

        var shared = Build(
            person: """<citationref hlink="_c"/>""",
            living: """<attribute type="Job" value="x"><citationref hlink="_c"/></attribute>""",
            other: citation + scan);
        var unshared = Build(person: """<citationref hlink="_c"/>""", other: citation + scan);

        Assert.Empty(Dead(shared).Documents.Single().Scans);
        Assert.Empty(shared.Images);
        Assert.Single(Dead(unshared).Documents.Single().Scans);
    }

    [Theory]
    [InlineData("Letters to Zoe Quick")]
    [InlineData("Letters to Cat Secret")]
    public void A_source_naming_someone_hidden_is_listed_with_a_warning_but_without_its_hidden_details(string title)
    {
        var site = BuildWithSource($"<stitle>{title}</stitle><sauthor>Zoe Quick</sauthor>");

        var source = Assert.Single(Dead(site).Events.Single().Sources);
        Assert.Equal((title, null, true), (source.Source.Title, source.Author, source.NamesHiddenPerson));
        Assert.Equal("To Zoe Quick", Assert.Single(source.Citations).Page);
        Assert.DoesNotContain("source-warning", PersonPage.Render(Dead(site), site).ToString());
        Assert.Contains("source-warning", SourcePage.Render(Assert.Single(site.Sources), site).ToString());
        Assert.Contains(site.Withheld, item => item.Kind == WithheldKind.ShownSourceTitle && item.Item.Contains(title));
    }

    [Theory]
    [InlineData("Letters to Zoe Quick", 0)]
    [InlineData("Letters to Cat Secret", 0)]
    [InlineData("Death register", 2)]
    public void Scans_of_a_source_naming_someone_hidden_are_left_out(string title, int expected)
    {
        var site = BuildWithSource($"""<stitle>{title}</stitle><objref hlink="_o1"/>""", citation: """<objref hlink="_o2"/>""", person: """<objref hlink="_o1"/>""");

        Assert.Equal(expected, site.Images.Count);
        Assert.Equal(expected, Assert.Single(site.Sources).Scans.Count);
        Assert.Equal(expected / 2, Dead(site).Photos.Count);
        Assert.Equal(2 - expected, site.Withheld.Count(item => item.Kind == WithheldKind.PhotoOrScan));
    }

    [Fact]
    public void A_citation_title_naming_someone_hidden_is_shown_with_a_warning_but_without_its_hidden_note()
    {
        var site = BuildWithSource("<stitle>Death register</stitle>", citation: """<noteref hlink="_n"/>""", other: Note("Zoe Quick said so."));

        var citation = Assert.Single(Assert.Single(Dead(site).Events.Single().Sources).Citations);
        Assert.Equal(("To Zoe Quick", true), (citation.Page, citation.NamesHiddenPerson));
        Assert.Empty(citation.Notes);
        Assert.DoesNotContain("source-warning", PersonPage.Render(Dead(site), site).ToString());
        Assert.Single(Regex.Matches(SourcePage.Render(Assert.Single(site.Sources), site).ToString(), "source-warning"));
        Assert.Contains(site.Withheld, item => item is { Kind: WithheldKind.ShownCitationTitle, Item: "Citation C1 \"To Zoe Quick\"" });
    }

    [Fact]
    public void A_citation_marked_private_is_never_shown()
    {
        var site = BuildWithSource("<stitle>Death register</stitle>", citationPrivacy: "priv=\"1\"");

        Assert.Empty(Dead(site).Events.Single().Sources);
        Assert.Empty(site.Sources);
    }

    [Fact]
    public void Other_sources_have_no_warning()
    {
        var site = BuildWithSource("<stitle>Death register</stitle>", title: "Entry 5");

        Assert.False(Assert.Single(Dead(site).Events.Single().Sources).NamesHiddenPerson);
        Assert.DoesNotContain("source-warning", PersonPage.Render(Dead(site), site).ToString());
    }

    [Fact]
    public void A_source_without_a_title_is_still_listed() =>
        Assert.Equal("Untitled source", Assert.Single(Dead(BuildWithSource("")).Events.Single().Sources).Source.Title);

    [Fact]
    public void A_source_marked_private_is_never_listed()
    {
        var site = BuildWithSource("<stitle>Letters to Zoe Quick</stitle>", "priv=\"1\"");

        Assert.Empty(Dead(site).Events.Single().Sources);
        Assert.Empty(site.Sources);
    }

    [Fact]
    public void A_private_link_to_a_child_hides_the_relationship_both_ways()
    {
        var site = Build(family: """<childref hlink="_kid" priv="1"/>""", people: """
            <person handle="_kid" id="I3"><gender>M</gender><name type="Birth Name"><first>Kit</first><surname>Dead</surname></name></person>
            """);

        Assert.Empty(Dead(site).Couples.Single().Children);
        Assert.Empty(site.FindPerson("I3").Parents);
    }

    [Fact]
    public void Text_from_gramps_cannot_become_html()
    {
        var site = Build(person: """<noteref hlink="_n"/>""", other: Note("&lt;script&gt;alert(1)&lt;/script&gt; {0}"));
        var page = PersonPage.Render(Dead(site), site).ToString();

        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt; {0}", page);
        Assert.DoesNotContain("<script>", page);
    }

    [Theory]
    [InlineData("../arthur.jpg")]
    [InlineData("missing.jpg")]
    public void Files_outside_the_media_folder_are_never_used(string path)
    {
        var site = Build(
            person: """<objref hlink="_o"/>""",
            other: $"""<objects><object handle="_o" id="O1"><file src="{path}" mime="image/jpeg" description="Scan"/></object></objects>""");

        Assert.Empty(site.Images);
        Assert.Contains(site.Withheld, item => item.Reason.Contains("not in the media folder"));
    }

    [Fact]
    public void Hidden_details_are_removed_from_images_but_rotation_is_kept()
    {
        var original = File.ReadAllBytes(RepositoryFiles.Find("samples/media/arthur.jpg"));
        var plain = ImageCleaner.Clean(original)!;
        byte[] sidewaysExif =
        [
            0xff, 0xe1, 0x00, 0x22, .. "Exif\0\0"u8, .. "II"u8, 0x2a, 0, 8, 0, 0, 0,
            1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0,
        ];
        byte[] comment = [0xff, 0xfe, 0x00, 0x08, .. "SECRET"u8];
        byte[] sideways = [.. original[..2], .. comment, .. sidewaysExif, .. plain.Content[2..]];

        Assert.Equal((800, 1000), (plain.Width, plain.Height));
        Assert.True(plain.Content.AsSpan().IndexOf("HiddenCameraName"u8) < 0);
        Assert.True(plain.Content.AsSpan().IndexOf("Exif"u8) < 0);

        var cleaned = ImageCleaner.Clean(sideways)!;
        Assert.True(cleaned.Content.AsSpan().IndexOf("SECRET"u8) < 0);
        Assert.Equal((1000, 800), (cleaned.Width, cleaned.Height));
        Assert.Null(ImageCleaner.Clean(original[..500]));
        Assert.Null(ImageCleaner.Clean("GIF89a"u8.ToArray()));
    }

    /// <summary>A census with Dan and Amy, who have died, and perhaps someone hidden. It has a note and a scan.</summary>
    private static PublishedSite BuildHousehold(string hidden, string description)
    {
        const string reference = """<eventref hlink="_c" role="Primary"/>""";
        return Build(
            events: $"""
                <event handle="_c" id="E2"><type>Census</type><dateval val="1980"/><place hlink="_p"/><description>{description}</description><noteref hlink="_n"/><citationref hlink="_cite"/></event>
                <event handle="_burial" id="E3"><type>Burial</type></event>
                <event handle="_probate" id="E4"><type>Probate</type></event>
                """,
            person: reference,
            living: hidden == "living" ? reference : "",
            people: $"""
                <person handle="_amy" id="I3"><gender>F</gender><name type="Birth Name"><first>Amy</first><surname>Dead</surname></name>{reference}<eventref hlink="_probate" role="Primary"/></person>
                <person handle="_bob" id="I4"><gender>M</gender><name type="Birth Name"><first>Bob</first><surname>Dead</surname></name><eventref hlink="_burial" role="Primary"/>{(hidden == "private link" ? reference.Replace("/>", " priv=\"1\"/>") : "")}</person>
                <person handle="_cat" id="I5" priv="1"><gender>F</gender><name type="Birth Name"><first>Cat</first><surname>Secret</surname></name>{(hidden == "private" ? reference : "")}</person>
                """,
            other: """
                <citations><citation handle="_cite" id="C1"><page>Folio 3</page><objref hlink="_o"/><sourceref hlink="_s"/></citation></citations>
                <sources><source handle="_s" id="S1"><stitle>Household returns</stitle></source></sources>
                <places><placeobj handle="_p" id="P1" type="Place"><pname value="Mill Street"/></placeobj></places>
                <objects><object handle="_o" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="Scan"/></object></objects>
                """ + Note("Seven at the table."));
    }

    /// <summary>Dan's burial, with one source. The page of its citation names someone living.</summary>
    private static PublishedSite BuildWithSource(string source, string privacy = "", string citation = "", string person = "", string title = "To Zoe Quick", string citationPrivacy = "", string other = "") => Samples.BuildSite(
        $"""
        <events><event handle="_death" id="E1"><type>Burial</type><dateval val="1990"/><citationref hlink="_cite"/></event></events>
        <people>{DeadPerson.Replace("{0}", person)}{LivingPerson.Replace("{0}", "")}
        <person handle="_cat" id="I5" priv="1"><gender>F</gender><name type="Birth Name"><first>Cat</first><surname>Secret</surname></name></person></people>
        <citations><citation handle="_cite" id="C1" {citationPrivacy}><dateval val="1991"/><page>{title}</page>{citation}<sourceref hlink="_s"/></citation></citations>
        <sources><source handle="_s" id="S1" {privacy}>{source}</source></sources>
        <objects><object handle="_o1" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="Scan 1"/></object><object handle="_o2" id="O2"><file src="arthur.jpg" mime="image/jpeg" description="Scan 2"/></object></objects>
        {other}
        """,
        Samples.Media);

    private static string Note(string text) => $"""<notes><note handle="_n" id="N1" type="General"><text>{text}</text></note></notes>""";

    private static PublishedPerson Dead(PublishedSite site) => site.FindPerson("I1");

    private static PublishedSite Build(string person = "", string living = "", string events = "", string family = "", string people = "", string other = "") => Samples.BuildSite(
        $"""
        <events><event handle="_death" id="E1"><type>Death</type><dateval val="1990"/></event>{events}</events>
        <people>{DeadPerson.Replace("{0}", person)}{LivingPerson.Replace("{0}", living)}{people}</people>
        <families><family handle="_f" id="F1"><rel type="Married"/><father hlink="_dead"/><mother hlink="_live"/>{family}</family></families>
        {other}
        """,
        Samples.Media);
}
