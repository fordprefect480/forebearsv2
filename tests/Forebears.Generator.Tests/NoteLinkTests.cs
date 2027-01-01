using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Dan's note, with links made in Gramps. Amy has died, Zoe is living, Cat is private and every name of Bob's is private.</summary>
public sealed class NoteLinkTests
{
    [Fact]
    public void Linked_words_lead_to_the_persons_page_and_stay_as_written()
    {
        var note = Publish("Dan met <Aunty Amy> & her cat.", "amy");

        Assert.Equal("Dan met <Aunty Amy> & her cat.", note.Text);
        var html = NoteText.Render(note, page: null).ToString();
        Assert.Matches("""^Dan met &lt;<a class="person [\w-]+" href="\.\./people/I3\.html">Aunty Amy</a>&gt; &amp; her cat\.$""", html);
    }

    [Theory]
    [InlineData("zoe")]
    [InlineData("cat")]
    [InlineData("bob")]
    [InlineData("missing")]
    public void Nothing_links_to_someone_who_must_not_be_identified(string handle)
    {
        var note = Publish("Dan met <Aunty Amy> there.", handle);

        Assert.Empty(note.People);
        Assert.DoesNotContain("<a", NoteText.Render(note, page: null).ToString());
    }

    [Theory]
    [InlineData("gramps://Citation/handle/amy")]
    [InlineData("https://example.org/amy")]
    public void Links_to_anything_else_are_left_as_text(string address) =>
        Assert.Empty(Publish("Dan met <Aunty Amy> there.", address, isWholeAddress: true).People);

    [Theory]
    [InlineData("  \n Dan met <Aunty Amy> there.")]
    [InlineData("😀 Dan met <Aunty Amy> 😀 there.")]
    [InlineData("Scan: https://1drv.ms/u/s!abc\nAunty Amy (https://1drv.ms/u/s!def) met <Aunty Amy> there.")]
    public void The_right_words_are_linked_when_positions_move(string text)
    {
        var note = Publish(text, "amy");

        var mention = Assert.Single(note.People);
        Assert.Equal("<Aunty Amy>", note.Text.Substring(mention.Start - 1, mention.Length + 2));
    }

    [Theory]
    [InlineData("0", "99")]
    [InlineData("5", "5")]
    [InlineData("-1", "4")]
    [InlineData("x", "4")]
    public void A_damaged_position_is_ignored(string start, string end) =>
        Assert.Empty(Build("Dan met Amy.", Style("amy", start, end)).People);

    [Fact]
    public void Only_the_first_of_two_overlapping_links_is_used()
    {
        var note = Build("Dan met Aunty Amy.", Style("amy", "8", "17") + Style("dead", "14", "17"));

        Assert.Equal("I3", Assert.Single(note.People).Person.GrampsId);
    }

    [Fact]
    public void A_persons_own_page_does_not_link_to_itself()
    {
        var note = Publish("Dan met <Aunty Amy>.", "amy");

        Assert.Equal(Html.Of($"{note.Text}").ToString(), NoteText.Render(note, note.People[0].Person.Page).ToString());
    }

    [Fact]
    public void A_long_note_never_splits_a_linked_name_or_loses_a_link()
    {
        var person = new PersonLink("I3", "Amy Dead", null, null);
        var text = new string('a', 155) + " Aunty Amy and then Amy " + new string('b', 300);
        var note = new PublishedNote(text, [new PersonMention(156, 9, person), new PersonMention(175, 3, person)]);

        foreach (var padding in Enumerable.Range(0, 12))
        {
            var moved = new PublishedNote(text[padding..], note.People.Select(mention => mention with { Start = mention.Start - padding }).ToList());

            var (start, rest) = NoteText.Split(moved);

            Assert.Equal(moved.Text, start.Text + rest.Text);
            Assert.Equal(["Aunty Amy", "Amy"], new[] { start, rest }.SelectMany(part => part.People.Select(mention => part.Text.Substring(mention.Start, mention.Length))));
        }
    }

    [Fact]
    public void Web_addresses_beside_a_name_still_link()
    {
        var html = NoteText.Render(Publish("See www.example.org about <Amy> or www.example.com.", "amy"), page: null).ToString();

        Assert.Equal(["https://www.example.org", "../people/I3.html", "https://www.example.com"], Regex.Matches(html, "href=\"(.*?)\"").Select(match => match.Groups[1].Value));
    }

    [Fact]
    public void Notes_on_every_kind_of_page_link_to_people()
    {
        var site = Samples.ReadWebsiteFamily().Site;

        Assert.Equal("William Ashford", Assert.Single(site.FindPerson("I0001").Notes.SelectMany(note => note.People)).Person.Name);
        Assert.Contains(site.Families.SelectMany(family => family.Notes).SelectMany(note => note.People), mention => mention.Person.Name == "Beatrice Birch");
        Assert.Contains(site.FindPerson("I0001").Events.SelectMany(lifeEvent => lifeEvent.Notes).SelectMany(note => note.People), mention => mention.Person.Name == "Beatrice Birch");
    }

    /// <param name="text">The words between angle brackets are linked. The brackets stay in the note.</param>
    private static PublishedNote Publish(string text, string target, bool isWholeAddress = false)
    {
        // Gramps counts an emoji as one character.
        var runes = text.EnumerateRunes().ToList();
        var start = runes.FindIndex(rune => rune.Value == '<') + 1;
        var end = runes.FindIndex(rune => rune.Value == '>');
        return Build(text, Style(target, $"{start}", $"{end}", isWholeAddress));
    }

    private static string Style(string target, string start, string end, bool isWholeAddress = false) =>
        $"""<style name="link" value="{(isWholeAddress ? "" : "gramps://Person/handle/")}{target}"><range start="{start}" end="{end}"/></style>""";

    private static PublishedNote Build(string text, string styles)
    {
        const string death = """<eventref hlink="_death" role="Primary"/>""";
        var site = Samples.BuildSite($"""
            <events><event handle="_death" id="E1"><type>Death</type><dateval val="1990"/></event></events>
            <people>
            <person handle="_dead" id="I1"><gender>M</gender><name type="Birth Name"><first>Dan</first><surname>Dead</surname></name>{death}<noteref hlink="_n"/></person>
            <person handle="_zoe" id="I2"><gender>F</gender><name type="Birth Name"><first>Zoe</first><surname>Quick</surname></name></person>
            <person handle="_amy" id="I3"><gender>F</gender><name type="Birth Name"><first>Amy</first><surname>Dead</surname></name>{death}</person>
            <person handle="_bob" id="I4"><gender>M</gender><name type="Birth Name" priv="1"><first>Bob</first><surname>Secret</surname></name>{death}</person>
            <person handle="_cat" id="I5" priv="1"><gender>F</gender><name type="Birth Name"><first>Cat</first><surname>Secret</surname></name>{death}</person>
            </people>
            <notes><note handle="_n" id="N1" type="General"><text>{System.Net.WebUtility.HtmlEncode(text)}</text>{styles}</note></notes>
            """);
        return Assert.Single(site.FindPerson("I1").Notes);
    }
}
