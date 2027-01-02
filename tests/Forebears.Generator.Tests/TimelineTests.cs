using System.Text.RegularExpressions;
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
    public void Four_military_events_in_a_row_share_a_heading_and_other_events_stay_outside()
    {
        var html = TimelineParts.Render(
        [
            Event("Education", 1907),
            Service("Enlisted", 1939), Service("Sailed", 1940), Service("Promoted", 1940), Service("Wounded", 1941),
            Event("Residence", 1941),
            Service("Returned home", 1942), Service("Discharged", 1943), Service("Awarded a medal", 1946),
        ]).ToString();

        var run = Assert.Single(Regex.Matches(html, "<ol class=\"timeline run-events\">.*?</ol>", RegexOptions.Singleline)).Value;
        Assert.Equal(["Enlisted", "Sailed", "Promoted", "Wounded"], Regex.Matches(run, "<h4 class=\"event-title\">(.*?)</h4>").Select(match => match.Groups[1].Value));
        Assert.DoesNotContain("Military Service", run);
        Assert.Equal(["Education", "Residence", "Returned home", "Discharged", "Awarded a medal"], Regex.Matches(html, "<h3 class=\"event-title\">(.*?)</h3>").Select(match => match.Groups[1].Value));
        Assert.Contains("<h3>Military Service</h3>\n<p>1939 to 1941</p>", html);
        Assert.Contains("<p class=\"timeline-year\">1939</p>", run);
    }

    [Fact]
    public void Bars_from_before_a_run_pass_its_heading_and_those_within_it_do_not()
    {
        IReadOnlyList<PublishedEvent> events = [Event("Occupation", 1938), Service("a", 1939), Service("b", 1940), Service("c", 1940), Service("d", 1941)];
        var run = Assert.Single(TimelineRuns.Find(events));
        var start = new BarPiece(1, BarPart.Start);
        var middle = new BarPiece(1, BarPart.Middle);
        var end = new BarPiece(1, BarPart.End);

        Assert.Equal([middle], TimelineRuns.FindBarsFromBefore(run, [[start], [end], [], [], []]));
        Assert.Empty(TimelineRuns.FindBarsFromBefore(run, [[], [start], [middle], [end], []]));
    }

    private static PublishedEvent Service(string description, int year) => Event("Military Service", year) with { Description = description };

    [Fact]
    public void Every_event_shows_its_year_beside_it_or_in_its_date()
    {
        var html = TimelineParts.Render(
        [
            Event("Enlisted", 1916),
            Event("Sailed", 1916),
            Event("Wounded", 1916) with { Date = SampleDates.Publish("24 May 1916") },
        ]).ToString();

        Assert.Equal(["", "<p class=\"event-when\">1916</p>", "<p class=\"event-when\">24 May 1916</p>"], html.Split("</h3>").Skip(1).Select(part => part[..part.IndexOf("</div>", StringComparison.Ordinal)].Trim()));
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
        var html = TimelineParts.Render(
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
    [InlineData("Marriage", "Married")]
    [InlineData("Engagement", "Engagement to")]
    [InlineData("Divorce", "Divorce from")]
    [InlineData("Marriage Banns", "Marriage Banns with")]
    public void Shared_events_name_the_partner(string type, string expected)
    {
        var partner = new PersonLink("I0002", "Beatrice Birch", null, null);

        var html = TimelineParts.Render([Event(type, 1927) with { Partner = partner }]).ToString();

        Assert.Contains($"{expected} <a class=\"person line-none\" href=\"../people/I0002.html\">Beatrice Birch</a>", html);
    }

    [Theory]
    [InlineData("Birth", null, "Born", "")]
    [InlineData("Death", "After a short illness", "Died", "<p class=\"event-about\">After a short illness</p>")]
    [InlineData("Occupation", "Carpenter", "Carpenter", "<p class=\"event-when\"><span class=\"event-type\">Occupation</span></p>")]
    [InlineData("Occupation", null, "Occupation", "")]
    [InlineData("Burial", "Plot 14", "Burial", "<p class=\"event-about\">Plot 14</p>")]
    public void Events_are_named_by_what_happened_if_that_is_clear(string type, string? description, string title, string details)
    {
        var html = TimelineParts.Render([new PublishedEvent(EventKinds.Find(type), type, null, SampleDates.Publish("1927"), null, description, []) { Year = 1927 }]).ToString();

        Assert.Contains($"<h3 class=\"event-title\">{title}</h3>", html);
        Assert.Equal(details, html.Split("</h3>")[1].Split("</div>")[0].Trim());
    }

    [Fact]
    public void A_long_description_is_a_title_like_any_other()
    {
        const string Description = "Sailed on a long voyage to visit an uncle, two cousins and a good many old friends";

        var html = TimelineParts.Render([new PublishedEvent(EventKind.Other, "Travel", null, SampleDates.Publish("1927"), null, Description, []) { Year = 1927 }]).ToString();

        Assert.Contains($"<h3 class=\"event-title\">{Description}</h3>", html);
        Assert.Equal("<p class=\"event-when\"><span class=\"event-type\">Travel</span></p>", html.Split("</h3>")[1].Split("</div>")[0].Trim());
    }

    [Theory]
    [InlineData("From 1907 to 1914", "<span class=\"event-type\">Education,</span> from 1907 to 1914")]
    [InlineData("April 1907", "<span class=\"event-type\">Education,</span> April 1907")]
    [InlineData("3 May 1907", "<span class=\"event-type\">Education,</span> 3 May 1907")]
    public void The_type_and_date_read_as_one_line(string date, string expected) =>
        Assert.Contains($">{expected}</p>", TimelineParts.Render([new PublishedEvent(EventKind.Other, "Education", null, SampleDates.Publish(date), null, "Public School", []) { Year = 1907 }]).ToString());

    [Fact]
    public void Only_the_first_photo_of_an_event_is_beside_it()
    {
        var html = TimelineParts.Render(
            [Event("Occupation", 1925) with { Photos = [new PublishedImage("O1.jpg", "The workshop", 800, 600), new PublishedImage("O2.jpg", null, 800, 600)] }],
            new PageLink("people/I1.html", "Arthur Ashford")).ToString();

        Assert.Contains("images/O1.html?from=people/I1.html", html);
        Assert.DoesNotContain("O2", html);
    }

    [Fact]
    public void Only_a_long_note_has_more_to_show()
    {
        var html = TimelineParts.Render([Event("Travel", 1929) with { Notes = [new PublishedNote("He loved the sea.\n\n", []), new PublishedNote(new string('a', 300), [])] }]).ToString();

        Assert.Contains("<div class=\"note\">He loved the sea.</div>", html);
        Assert.Contains("<div class=\"note\"><span class=\"note-start\">aaa", html);
        Assert.Single(html.Split("rest-of-note").Skip(1));
    }

    [Theory]
    [InlineData("Short sentence. ", "He slept in no. 12 cabin with the others that spring. ")]
    [InlineData("word ", "word ")]
    [InlineData("a", "a")]
    [InlineData("😀", "😀")]
    [InlineData("First line\n", "Second line\n")]
    public void A_long_note_is_split_without_losing_anything(string first, string repeated)
    {
        var note = first + string.Concat(Enumerable.Repeat(repeated, 400 / repeated.Length + 1));

        var (start, rest) = NoteStart.Split(note);

        Assert.Equal(note, start + rest);
        Assert.InRange(start.Length, 80, 160);
        Assert.False(char.IsHighSurrogate(start[^1]));
    }

    [Fact]
    public void A_long_note_pauses_at_the_end_of_a_sentence()
    {
        var sentence = "He worked at no. 12 shed on the wharf, and his sister remembered that they painted the doors there together in spring.";

        var (start, rest) = NoteStart.Split($"{sentence} The work was hard, but {new string('x', 300)}");

        Assert.Equal(sentence, start);
        Assert.StartsWith(" The work", rest);
    }

    [Fact]
    public void Only_events_with_a_place_have_a_pin()
    {
        var html = TimelineParts.Render([Event("Birth", 1901) with { Place = new PageLink("places/P1.html", "Wattle Creek") }, Event("Travel", 1929)]).ToString();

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
        var html = TimelineParts.Render([Event("Born", 1901), Event("Baptised", 1901), Event("Married", 1927), Event("Moved", 1901)]).ToString();

        Assert.Equal(
            ["", " repeated", "", ""],
            html.Split("class=\"timeline-year").Skip(1).Select(part => part[..part.IndexOf('"')]));
    }

    [Fact]
    public void Ages_go_under_the_year_and_are_shown_again_only_if_they_change()
    {
        var html = TimelineParts.Render(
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
    public void Nothing_from_before_a_period_is_beside_its_bar_when_the_order_goes_back() => Assert.Equal(
        ["", "", "1 Start", "1 End"],
        ArrangeBars(Period("Worked", 1919, 1964), Event("Lived", 1901), Period("Served", 1939, 1945), Event("Married", 1942)));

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

    [Fact]
    public void Wording_depends_on_the_kind_of_event_and_not_on_its_title()
    {
        Assert.Equal("Birth", TimelineParts.RenderEventTitle(new PublishedEvent(EventKind.Other, "Birth", null, null, null, null, []), _ => Html.Empty).ToString());
        Assert.Equal(EventKind.Other, EventKinds.Find("birth"));
        Assert.Equal(EventKind.MilitaryService, EventKinds.Find("Military Service"));
    }

    private static PublishedEvent Event(string title, int? year) => new(EventKinds.Find(title), title, null, year is null ? null : SampleDates.Publish($"{year}"), null, null, []) { Year = year };

    private static EventDate Read(string date) => GrampsDateReader.ReadFrom(XElement.Parse($"<event>{date}</event>"))!;
}
