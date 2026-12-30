using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

public class OneDriveLinkTests
{
    [Theory]
    [InlineData("https://1drv.ms/b/s!Example?e=abc123")]
    [InlineData("1drv.ms/b/s!Example")]
    [InlineData("HTTPS://1DRV.MS/b/s!Example")]
    [InlineData("https://onedrive.live.com/?id=EXAMPLE&cid=1")]
    [InlineData("https://www.onedrive.com/example")]
    [InlineData("https://example-my.sharepoint.com/:b:/g/personal/example")]
    [InlineData("* https://1drv.ms/b/one\n* https://1drv.ms/b/two")]
    [InlineData("Scans:\n* https://1drv.ms/b/one\n* https://1drv.ms/b/two")]
    [InlineData("Page 1: https://1drv.ms/b/one \nPage 2: https://1drv.ms/b/two")]
    [InlineData("(https://1drv.ms/b/one)")]
    public void Text_with_nothing_but_links_is_left_out(string text) => Assert.Null(OneDriveLinks.RemoveFrom(text));

    [Theory]
    [InlineData("A cutting (https://1drv.ms/b/one) from the paper.", "A cutting from the paper.")]
    [InlineData("See https://1drv.ms/b/one, or ask Ann.", "See, or ask Ann.")]
    [InlineData("He was a baker.\nhttps://1drv.ms/b/one\nHe sang.", "He was a baker.\nHe sang.")]
    [InlineData("Scans:\nhttps://1drv.ms/b/one\n\nHe sang.", "He sang.")]
    [InlineData("https://example.org/paper\nhttps://1drv.ms/b/one", "https://example.org/paper")]
    [InlineData("Occupations:\nBaker\nhttps://1drv.ms/b/one", "Occupations:\nBaker")]
    public void The_words_around_a_link_are_kept(string text, string expected) => Assert.Equal(expected, OneDriveLinks.RemoveFrom(text));

    [Theory]
    [InlineData("He  kept two spaces ( ) and:\n")]
    [InlineData("https://example.org/1drv.ms/page")]
    [InlineData("https://1drv.ms.example.org/page")]
    [InlineData("https://example.sharepoint.com/page")]
    [InlineData(null)]
    public void Other_text_is_not_changed(string? text) => Assert.Equal(text, OneDriveLinks.RemoveFrom(text));

    /// <summary>Checks the files that would be uploaded, because a link could reach the site through any text field.</summary>
    [Fact]
    public void Links_in_any_field_reach_no_file()
    {
        const string link = "https://1drv.ms/b/s!Example";
        var site = Samples.BuildSite(
            $"""
            <events><event handle="_e" id="E1"><type>Burial</type><dateval val="1990"/><description>Lawn cemetery {link}</description><noteref hlink="_n"/><citationref hlink="_c"/></event></events>
            <people><person handle="_p" id="I1"><gender>M</gender><name type="Birth Name"><first>Dan</first><surname>Dead</surname></name><eventref hlink="_e" role="Primary"/><objref hlink="_o"/><noteref hlink="_n"/></person></people>
            <citations><citation handle="_c" id="C1"><page>Page 3 {link}</page><noteref hlink="_n"/><sourceref hlink="_s"/></citation></citations>
            <sources><source handle="_s" id="S1"><stitle>Parish register {link}</stitle><sauthor>The parish {link}</sauthor><spubinfo>{link}</spubinfo><noteref hlink="_n"/></source></sources>
            <objects><object handle="_o" id="O1"><file src="arthur.jpg" mime="image/jpeg" description="Dan at work {link}"/></object></objects>
            <notes><note handle="_n" id="N1" type="General"><text>Kept words.
            {link}</text></note></notes>
            """,
            Samples.Media);
        var folder = Path.Combine(Path.GetTempPath(), $"forebears-{Guid.NewGuid():N}");
        try
        {
            SiteWriter.Write(site, folder);
            var pages = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(file => Path.GetExtension(file) is ".html" or ".js" or ".json")
                .Select(File.ReadAllText)
                .ToList();

            Assert.DoesNotContain(pages, page => page.Contains("1drv", StringComparison.OrdinalIgnoreCase));
            Assert.All(
                ["Lawn cemetery", "Page 3", "Parish register", "The parish", "Dan at work", "Kept words."],
                words => Assert.Contains(pages, page => page.Contains(words)));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
