using System.Text;
using Forebears.Generator.Gramps;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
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

        Assert.Equal([text], Dead(site).Notes);
    }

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

    /// <summary>The page never names a witness, so an ancestor's own event stays. Its photos may show the witness, so they go.</summary>
    [Theory]
    [InlineData("Primary", new[] { "Death" })]
    [InlineData("Witness", new[] { "Census", "Death" })]
    public void An_event_shared_with_a_living_person_depends_on_their_role(string role, string[] expectedEvents)
    {
        var site = Build(
            events: """<event handle="_c" id="E2"><type>Census</type><dateval val="1980"/><objref hlink="_o"/></event>""",
            person: """<eventref hlink="_c" role="Primary"/>""",
            living: $"""<eventref hlink="_c" role="{role}"/>""",
            other: """<objects><object handle="_o" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="Scan"/></object></objects>""");

        Assert.Equal(expectedEvents, Dead(site).Events.Select(lifeEvent => lifeEvent.Title));
        Assert.Empty(site.Images);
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

    [Fact]
    public void A_private_link_to_a_child_hides_the_relationship_both_ways()
    {
        var site = Build(family: """<childref hlink="_kid" priv="1"/>""", people: """
            <person handle="_kid" id="I3"><gender>M</gender><name type="Birth Name"><first>Kit</first><surname>Dead</surname></name></person>
            """);

        Assert.Empty(Dead(site).Couples.Single().Children);
        Assert.Empty(site.People.Single(person => person.Link.GrampsId == "I3").Parents);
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

    private static string Note(string text) => $"""<notes><note handle="_n" id="N1" type="General"><text>{text}</text></note></notes>""";

    private static PublishedPerson Dead(PublishedSite site) => site.People.Single(person => person.Link.GrampsId == "I1");

    private static PublishedSite Build(string person = "", string living = "", string events = "", string family = "", string people = "", string other = "")
    {
        var xml = $"""
            <database xmlns="http://gramps-project.org/xml/1.7.2/">
            <events><event handle="_death" id="E1"><type>Death</type><dateval val="1990"/></event>{events}</events>
            <people>{DeadPerson.Replace("{0}", person)}{LivingPerson.Replace("{0}", living)}{people}</people>
            <families><family handle="_f" id="F1"><rel type="Married"/><father hlink="_dead"/><mother hlink="_live"/>{family}</family></families>
            {other}
            </database>
            """;
        var settings = TreeBuilder.Settings with
        {
            Branches = TreeBuilder.Settings.Branches.Select(branch => branch with { StartingPersonGrampsId = "I1" }).ToList(),
            DefaultPersonGrampsId = "I1",
        };
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, xml, Encoding.UTF8);
            return ReportData.Create(
                GrampsXmlReader.ReadFile(path),
                settings,
                new DateOnly(2026, 1, 1),
                new MediaFolder(RepositoryFiles.Find("samples/media"))).Site;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
