using System.Text.RegularExpressions;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Photos sections, from a few large photos to rows of small ones, and the way through them.</summary>
public class PhotoTests
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(12, false)]
    [InlineData(13, true)]
    public void Many_photos_become_rows_of_small_ones(int count, bool expectsRows)
    {
        var page = RenderPerson(BuildSiteWithPhotos(count));

        Assert.Equal(count, Regex.Count(page, "<figure id=\"photo-"));
        Assert.Equal(expectsRows, page.Contains("photo-rows"));
        Assert.Equal(expectsRows, page.Contains($"Show all {count} photos"));
        Assert.Equal(expectsRows ? 0 : count, Regex.Count(page, "<figcaption>"));
        Assert.Equal(expectsRows ? count : 0, Regex.Count(page, "-thumbnail.jpg"));
    }

    [Fact]
    public void Only_the_first_twelve_photos_show_until_the_rest_are_asked_for()
    {
        var parts = RenderPerson(BuildSiteWithPhotos(15)).Split("<details class=\"all-photos\">");

        Assert.Equal(12, Regex.Count(parts[0], "<figure"));
        Assert.Equal(3, Regex.Count(parts[1], "<figure"));
    }

    [Fact]
    public void Previous_and_next_follow_the_order_of_the_page()
    {
        var site = BuildSiteWithPhotos(3);

        var middle = RenderPhoto(site, "O2");
        Assert.Contains("Photo 2 of 3<", middle);
        Assert.Contains("rel=\"prev\" href=\"../images/O1.html?from=people/I1.html\"", middle);
        Assert.Contains("rel=\"next\" href=\"../images/O3.html?from=people/I1.html\"", middle);
        Assert.Contains("href=\"../people/I1.html#photo-O2\"", middle);

        Assert.DoesNotContain("rel=\"prev\"", RenderPhoto(site, "O1"));
        Assert.DoesNotContain("rel=\"next\"", RenderPhoto(site, "O3"));
    }

    [Fact]
    public void A_single_photo_has_nowhere_to_step_to() =>
        Assert.DoesNotContain("photo-steps", RenderPhoto(BuildSiteWithPhotos(1), "O1"));

    [Fact]
    public void Private_photos_are_not_counted_or_stepped_to()
    {
        var site = BuildSiteWithPhotos(4, privatePhoto: 2);

        var photo = RenderPhoto(site, "O1");
        Assert.Contains("Photo 1 of 3<", photo);
        Assert.Contains("rel=\"next\" href=\"../images/O3.html", photo);
        Assert.DoesNotContain("O2", RenderPerson(site) + photo + RenderPhoto(site, "O3"));
    }

    [Fact]
    public void A_photo_on_two_pages_has_buttons_for_each_and_shows_one_set()
    {
        var site = BuildSiteWithPhotos(3, photosOfSecondPerson: [3, 1]);

        var steps = RenderPhoto(site, "O3").Split("<nav class=\"photo-steps\"")[1..];
        Assert.Equal(2, steps.Length);
        Assert.Contains("Photo 3 of 3 from the page of Ann Lee", steps[0]);
        Assert.Contains("Photo 1 of 2 from the page of Ben Lee", steps[1]);
        Assert.DoesNotContain(" hidden>", steps[0]);
        Assert.Contains(" hidden>", steps[1]);
    }

    [Theory]
    [InlineData(3000, 2000, "O1-small.jpg 1200w, ../media/O1.jpg 3000w")]
    [InlineData(2000, 3000, "O1-small.jpg 800w, ../media/O1.jpg 2000w")]
    [InlineData(1200, 800, null)]
    public void A_large_photo_offers_its_smaller_copy_too(int width, int height, string? expectedChoice)
    {
        var site = BuildSiteWithPhotos(1);
        var photo = site.ImagePages.Single() with { Image = new PublishedImage("O1.jpg", null, width, height) };

        var html = ImagePage.Render(photo, site).ToString();
        Assert.Equal(expectedChoice is not null, html.Contains("srcset"));
        Assert.Contains(expectedChoice ?? "src=\"../media/O1.jpg\"", html);
        Assert.DoesNotContain("srcset", ImagePage.Render(photo with { IsScan = true }, site).ToString());
    }

    [Theory]
    [InlineData("25", "10", "75", "70", 400, 600)]
    [InlineData("75", "70", "25", "10", 400, 600)]
    [InlineData("50", "0", "120", "100", 400, 1000)]
    [InlineData("0", "0", "100", "100", null, null)]
    [InlineData("0", "0", "0", "0", null, null)]
    [InlineData("left", "0", "50", "50", null, null)]
    public void A_portrait_shows_the_part_chosen_in_gramps(string x1, string y1, string x2, string y2, int? width, int? height)
    {
        var region = $"""<region corner1_x="{x1}" corner1_y="{y1}" corner2_x="{x2}" corner2_y="{y2}"/>""";
        var site = BuildSiteWithPhotos(2, photosOfSecondPerson: [1], firstRegion: region);

        var expected = width is null
            ? new PublishedPortrait("O1.jpg", "O1-thumbnail.jpg", 800, 1000, IsCropped: false)
            : new PublishedPortrait("O1-portrait-I1.jpg", "O1-portrait-I1-thumbnail.jpg", width.Value, height!.Value, IsCropped: true);
        Assert.Equal(expected, site.FindPerson("I1").Portrait);
        Assert.Contains($"src=\"../media/{expected.FileName}\" width=\"{expected.Width}\"", RenderPerson(site));

        // The crop is for one person's portrait only.
        Assert.Equal("O1.jpg", site.FindPerson("I2").Portrait!.FileName);
        Assert.Equal((800, 1000), (site.FindPerson("I1").Photos[0].Width, site.FindPerson("I1").Photos[0].Height));
    }

    [Fact]
    public void A_private_photo_gives_no_portrait_even_when_cropped()
    {
        var site = BuildSiteWithPhotos(2, privatePhoto: 1, firstRegion: """<region corner1_x="0" corner1_y="0" corner2_x="50" corner2_y="50"/>""");

        Assert.Equal("O2.jpg", site.FindPerson("I1").Portrait!.FileName);
        Assert.All(site.Images, image => Assert.Empty(image.Portraits));
    }

    [Fact]
    public void Notes_come_before_photos()
    {
        var page = RenderPerson(BuildSiteWithPhotos(1));

        Assert.True(page.IndexOf("<section id=\"notes\">", StringComparison.Ordinal) is var notes and > 0
            && notes < page.IndexOf("<section id=\"photos\">", StringComparison.Ordinal));
    }

    private static string RenderPerson(PublishedSite site) => PersonPage.Render(site.FindPerson("I1"), site).ToString();

    private static string RenderPhoto(PublishedSite site, string id) =>
        ImagePage.Render(site.ImagePages.Single(page => page.Image.FileName == $"{id}.jpg"), site).ToString();

    private static PublishedSite BuildSiteWithPhotos(int count, int? privatePhoto = null, int[]? photosOfSecondPerson = null, string firstRegion = "")
    {
        var numbers = Enumerable.Range(1, count).ToList();
        return Samples.BuildSite(
            $"""
            <events><event handle="_e1" id="E1"><type>Death</type><dateval val="1950"/></event><event handle="_e2" id="E2"><type>Death</type><dateval val="1960"/></event></events>
            <people>
            <person handle="_p1" id="I1"><name type="Birth Name"><first>Ann</first><surname>Lee</surname></name><eventref hlink="_e1" role="Primary"/>{Refer(numbers, firstRegion)}<noteref hlink="_n1"/></person>
            <person handle="_p2" id="I2"><name type="Birth Name"><first>Ben</first><surname>Lee</surname></name><eventref hlink="_e2" role="Primary"/>{Refer(photosOfSecondPerson ?? [])}</person>
            </people>
            <objects>{string.Concat(numbers.Select(number => $"""<object handle="_o{number}" id="O{number}"{(number == privatePhoto ? " priv=\"1\"" : "")}><file src="arthur.jpg" mime="image/jpeg" description="Caption {number}"/></object>"""))}</objects>
            <notes><note handle="_n1" id="N1" type="Person Note"><text>A note about Ann.</text></note></notes>
            """,
            Samples.Media);

        static string Refer(IEnumerable<int> photos, string firstRegion = "") =>
            string.Concat(photos.Select((number, index) => $"""<objref hlink="_o{number}">{(index == 0 ? firstRegion : "")}</objref>"""));
    }
}
