using System.Text.RegularExpressions;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

public sealed class ExternalLinkTests
{
    [Theory]
    [InlineData("See https://example.org/a.", "https://example.org/a")]
    [InlineData("(www.example.org/a)", "https://www.example.org/a")]
    [InlineData("https://example.org/wiki/Ashford_(town), and more", "https://example.org/wiki/Ashford_(town)")]
    [InlineData("https://example.org/a: the ship's log", "https://example.org/a")]
    [InlineData("http://example.org/?a=1&b=2", "http://example.org/?a=1&amp;b=2")]
    [InlineData("https://archive.example.org/web/2020/https://example.org/a", "https://archive.example.org/web/2020/https://example.org/a")]
    public void An_address_becomes_a_link_without_the_sentences_punctuation(string text, string address)
    {
        var html = ExternalLinks.Render(text).ToString();

        Assert.Equal(address, Assert.Single(Regex.Matches(html, "href=\"(.*?)\"")).Groups[1].Value);
        Assert.Contains("target=\"_blank\" rel=\"noopener noreferrer\"", html);
        Assert.Contains("(opens another site in a new tab)", html);
    }

    [Theory]
    [InlineData("amy@www.example.org")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https:// and www. alone")]
    [InlineData("<b onclick='x'>Not a link</b>")]
    public void Other_text_stays_as_text(string text) => Assert.Equal(Html.Of($"{text}").ToString(), ExternalLinks.Render(text).ToString());

    [Fact]
    public void Text_around_an_address_is_still_made_safe()
    {
        var html = ExternalLinks.Render("<i>x</i> https://example.org/\"onclick='y' <b>").ToString();

        Assert.StartsWith("&lt;i&gt;x&lt;/i&gt; <a ", html);
        Assert.Contains("href=\"https://example.org/\"", html);
        Assert.EndsWith("&lt;b&gt;", html);
    }

    [Fact]
    public void A_long_address_is_shown_shortened_but_links_in_full()
    {
        var address = $"https://example.org/{new string('a', 200)}";

        var html = ExternalLinks.Render(address).ToString();

        Assert.Contains($"href=\"{address}\"", html);
        Assert.Contains($">example.org/{new string('a', 47)}…<", html);
        Assert.Equal(60, ExternalLinks.MeasureShown(address));
    }

    [Fact]
    public void A_long_note_never_splits_an_address()
    {
        var address = $"https://example.org/{new string('a', 300)}";

        Assert.Equal(("See ", $"{address} and more"), NoteStart.Split($"See {address} and more"));
        Assert.Equal((address, " and more"), NoteStart.Split($"{address} and more"));
    }
}
