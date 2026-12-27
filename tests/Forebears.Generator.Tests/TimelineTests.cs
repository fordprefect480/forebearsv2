using System.Xml.Linq;
using Forebears.Generator.Gramps;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

public class TimelineTests
{
    [Theory]
    [InlineData("<dateval val='1927-04-09'/>", 1927, "9 April 1927")]
    [InlineData("<dateval val='1927-04'/>", 1927, "April 1927")]
    [InlineData("<dateval val='1927'/>", 1927, "1927")]
    [InlineData("<dateval val='1870' type='about'/>", 1870, "about 1870")]
    [InlineData("<dateval val='1870' type='before'/>", 1870, "before 1870")]
    [InlineData("<dateval val='1870' quality='estimated'/>", 1870, "1870 (est.)")]
    [InlineData("<dateval val='1870' type='about' quality='calculated'/>", 1870, "1870 (est.)")]
    [InlineData("<dateval val='1870' type='before' quality='estimated'/>", 1870, "before 1870 (est.)")]
    [InlineData("<daterange start='1860' stop='1870' quality='calculated'/>", 1860, "between 1860 and 1870 (est.)")]
    [InlineData("<daterange start='1860' stop='1870'/>", 1860, "between 1860 and 1870")]
    [InlineData("<datespan start='1907' stop='1914'/>", 1907, "from 1907 to 1914")]
    [InlineData("<datestr val='One Easter'/>", null, "One Easter")]
    [InlineData("<dateval val='1350' cformat='Islamic'/>", null, "1350 (Islamic calendar)")]
    public void A_date_gives_a_year_and_wording_that_keeps_any_doubt(string date, int? year, string text)
    {
        var read = Read(date);

        Assert.Equal((year, text), (read.Year, read.Text));
    }

    [Fact]
    public void Every_event_shows_its_year_beside_it_or_in_its_date()
    {
        var html = PageParts.RenderTimeline(
        [
            Event("Enlisted", 1916),
            Event("Sailed", 1916),
            Event("Wounded", 1916) with { Date = "24 May 1916" },
        ]).ToString();

        Assert.Equal(["", "<p>1916</p>", "<p>24 May 1916</p>"], html.Split("</h3>").Skip(1).Select(part => part[..part.IndexOf("</div>", StringComparison.Ordinal)].Trim()));
    }

    [Theory]
    [InlineData("<dateval val='1927-04-09'/>", 26)]
    [InlineData("<dateval val='1927-03-01'/>", 25)]
    [InlineData("<dateval val='1927-05'/>", 26)]
    [InlineData("<dateval val='1970'/>", 69)]
    [InlineData("<datespan start='1907' stop='1914'/>", 6)]
    [InlineData("<datespan start='1920-06-01' stop='1930-06-01'/>", 19)]
    [InlineData("<dateval val='1930' type='about'/>", 29)]
    [InlineData("<dateval val='1901-04-14'/>", null)]
    [InlineData("<dateval val='1890'/>", null)]
    [InlineData("<dateval val='2022'/>", null)]
    [InlineData("<dateval val='1930' type='before'/>", null)]
    [InlineData("<daterange start='1920' stop='1950'/>", null)]
    [InlineData("<datestr val='One Easter'/>", null)]
    public void Ages_count_full_years_and_use_the_start_of_a_period(string date, int? expected) =>
        Assert.Equal(expected, AgeCalculator.FindAge(Read("<dateval val='1901-03-02'/>"), Read(date)));

    [Fact]
    public void With_only_years_known_the_age_is_the_difference_between_them() =>
        Assert.All(Enumerable.Range(1871, 100), year =>
            Assert.Equal(year - 1870, AgeCalculator.FindAge(Read("<dateval val='1870'/>"), Read($"<dateval val='{year}'/>"))));

    [Fact]
    public void Two_approximate_dates_give_no_age() =>
        Assert.Null(AgeCalculator.FindAge(Read("<dateval val='1870' type='about'/>"), Read("<dateval val='1900' type='about'/>")));

    [Fact]
    public void The_line_ends_at_death_and_unclear_years_are_listed_below()
    {
        var html = PageParts.RenderTimeline(
        [
            Event("Born", 1901),
            Period("Worked", 1919, 1964),
            Event("Died", 1970) with { IsDeath = true },
            Event("Buried", 1970) with { IsAfterDeath = true },
            Event("Travelled", null),
        ]).ToString();

        Assert.Contains("<li class=\"period\">\n<div class=\"timeline-when\">\n<p class=\"timeline-year\">1919", html);
        Assert.Contains("<li class=\"end-of-line\">\n<div class=\"timeline-when\">\n<p class=\"timeline-year\">1970", html);
        Assert.Single(html.Split("end-of-line").Skip(1));
        Assert.Contains("<li class=\"after-death\">", html);
        Assert.True(html.IndexOf("Travelled", StringComparison.Ordinal) > html.IndexOf("Without a clear year", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Marriage", "Marriage to")]
    [InlineData("Divorce", "Divorce from")]
    [InlineData("Marriage Banns", "Marriage Banns with")]
    public void Shared_events_name_the_partner(string type, string expected)
    {
        var partner = new PersonLink("I0002", "Beatrice Birch", null, null);

        var html = PageParts.RenderTimeline([Event(type, 1927) with { Partner = partner }]).ToString();

        Assert.Contains($"{expected} <a class=\"person line-none\" href=\"../people/I0002.html\">Beatrice Birch</a>", html);
    }

    [Fact]
    public void Only_events_with_a_place_have_a_pin()
    {
        var html = PageParts.RenderTimeline([Event("Birth", 1901) with { Place = new PageLink("places/P1.html", "Wattle Creek") }, Event("Travel", 1929)]).ToString();

        Assert.Contains("<p class=\"event-place\"><a href=\"../places/P1.html\">Wattle Creek</a></p>", html);
        Assert.Single(html.Split("event-place").Skip(1));
    }

    [Fact]
    public void A_photo_is_one_link_that_says_what_it_opens()
    {
        var html = PageParts.RenderPhotos([new PublishedImage("O1.jpg", "The workshop", 800, 600), new PublishedImage("O2.jpg", null, 800, 600)], new PageLink("people/I1.html", "Arthur Ashford")).ToString();

        Assert.Equal(2, html.Split("<a ").Length - 1);
        Assert.Contains("alt=\"See larger photo: The workshop\"", html);
        Assert.Contains("alt=\"See larger photo: Photo from the page of Arthur Ashford\"", html);
    }

    [Fact]
    public void Events_in_a_row_show_a_shared_year_once()
    {
        var html = PageParts.RenderTimeline([Event("Born", 1901), Event("Baptised", 1901), Event("Married", 1927), Event("Moved", 1901)]).ToString();

        Assert.Equal(
            ["", " repeated", "", ""],
            html.Split("class=\"timeline-year").Skip(1).Select(part => part[..part.IndexOf('"')]));
    }

    [Fact]
    public void Ages_go_under_the_year_and_are_shown_again_only_if_they_change()
    {
        var html = PageParts.RenderTimeline(
        [
            Event("Married", 1927) with { Age = 25 },
            Event("Moved", 1927) with { Age = 25 },
            Event("Promoted", 1927) with { Age = 26 },
            Event("Retired", 1928) with { Age = 26 },
        ]).ToString();

        Assert.Equal(
            ["\" style=\"--digits: 2\">Age 25", " repeated\" style=\"--digits: 2\">Age 25", "\" style=\"--digits: 2\">Age 26", "\" style=\"--digits: 2\">Age 26"],
            html.Split("class=\"timeline-age").Skip(1).Select(part => part[..part.IndexOf("</p>", StringComparison.Ordinal)]));
    }

    [Fact]
    public void Bars_run_past_the_events_that_happened_during_them() => Assert.Equal(
        ["", "2 Start", "2 Middle, 1 Start", "2 Middle, 1 Middle", "2 Middle, 1 End", "2 EndAtEvent", ""],
        ArrangeBars(Event("Born", 1901), Period("Worked", 1919, 1964), Period("Lived", 1925, 1930),
            Event("Married", 1927), Event("Travelled", 1929), Event("Retired", 1964), Event("Died", 1970)));

    [Fact]
    public void Periods_with_nothing_during_them_have_no_bar() => Assert.Equal(
        ["", "", "", ""],
        ArrangeBars(Period("Lived", 1900, 1905), Period("Lived", 1905, 1910), Event("Married", 1910), Event("Died", 1950)));

    [Fact]
    public void A_third_overlapping_period_has_no_bar() => Assert.Equal(
        ["2 Start", "2 Middle, 1 Start", "2 Middle, 1 Middle", "2 End, 1 End"],
        ArrangeBars(Period("Worked", 1900, 1950), Period("Lived", 1901, 1950), Period("Served", 1902, 1950), Event("Married", 1910)));

    [Fact]
    public void Estimated_periods_have_bars_too()
    {
        var period = Read("<datespan start='1900' stop='1950' quality='estimated'/>");

        Assert.Equal(
            ["1 Start", "1 End"],
            ArrangeBars(Event("Worked", 1900) with { Start = period.WrittenStart, End = period.WrittenEnd }, Event("Married", 1910)));
    }

    [Fact]
    public void When_periods_begin_together_the_longest_comes_first()
    {
        string[] dates = ["<datespan start='1901' stop='1906'/>", "<datespan start='1901' stop='1913' quality='estimated'/>", "<dateval val='1901'/>"];

        Assert.Equal(
            ["from 1901 to 1913 (est.)", "from 1901 to 1906", "1901"],
            dates.Select(Read).OrderBy(date => date.RecordedOrder).Select(date => date.Text));
    }

    [Fact]
    public void Bars_never_pass_a_death() => Assert.Equal(
        ["1 Start", "1 Middle", "1 EndAtEvent"],
        ArrangeBars(Period("Lived", 1900, 1950), Event("Married", 1910), Event("Died", 1940) with { IsDeath = true }));

    [Fact]
    public void Approximate_dates_are_ordered_by_the_year_written()
    {
        string[] dates = ["<dateval val='1927' type='about'/>", "<dateval val='1919'/>", "<dateval val='1925' type='before'/>", "<dateval val='1927-04-09'/>"];

        Assert.Equal([1919, 1925, 1927, 1927], dates.Select(Read).OrderBy(date => date.RecordedOrder).Select(date => date.Year!.Value));
    }

    private static List<string> ArrangeBars(params PublishedEvent[] events) =>
        TimelineBars.Arrange(events).Select(pieces => string.Join(", ", pieces.Select(piece => $"{piece.Lane} {piece.Part}"))).ToList();

    private static PublishedEvent Period(string title, int start, int end) =>
        Event(title, start) with { Start = WholeYear(start), End = WholeYear(end) };

    private static DayRange WholeYear(int year) => new(new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));

    private static PublishedEvent Event(string title, int? year) => new(title, null, year?.ToString(), null, null, []) { Year = year };

    private static EventDate Read(string date) => GrampsDateReader.ReadFrom(XElement.Parse($"<event>{date}</event>"))!;
}
