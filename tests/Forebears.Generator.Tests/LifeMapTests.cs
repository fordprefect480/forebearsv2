using System.Diagnostics;
using System.Text.RegularExpressions;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

public sealed class LifeMapTests
{
    private const string Town = """<placeobj handle="_town" id="P1" type="Town"><pname value="Wattle Creek"/><coord long="149.1" lat="-33.28"/></placeobj>""";
    private const string Port = """<placeobj handle="_port" id="P2" type="Town"><pname value="Port Larkin"/><coord long="151.78" lat="-32.93"/></placeobj>""";

    [Theory]
    [InlineData("-33.28", "149.1", -33.28, 149.1)]
    [InlineData("-33,28", "149,1", -33.28, 149.1)]
    [InlineData("33", "18", 33, 18)]
    [InlineData("50° 30′ 36.0″ N", "4° 15′ W", 50.51, -4.25)]
    [InlineData("S33.5", "149.5E", -33.5, 149.5)]
    [InlineData("50:30:36", "-4:15:00", 50.51, -4.25)]
    public void Coordinates_are_read_as_people_type_them(string latitude, string longitude, double north, double east)
    {
        var coordinates = Coordinates.Read(latitude, longitude)!;
        Assert.Equal(north, coordinates.Latitude, 5);
        Assert.Equal(east, coordinates.Longitude, 5);
    }

    [Theory]
    [InlineData("", "149.1")]
    [InlineData(null, null)]
    [InlineData("north of town", "149.1")]
    [InlineData("95", "149.1")]
    [InlineData("50° 75′ N", "4")]
    [InlineData("50 E", "4 N")]
    public void Unclear_coordinates_are_left_out(string? latitude, string? longitude) =>
        Assert.Null(Coordinates.Read(latitude, longitude));

    [Fact]
    public void A_house_uses_its_own_coordinates_or_else_its_towns()
    {
        var stops = FindStops(
            Town + """
            <placeobj handle="_house" id="P3" type="Building"><pname value="Old House"/><placeref hlink="_town"/></placeobj>
            <placeobj handle="_farm" id="P4" type="Farm"><pname value="Long Paddock"/><placeref hlink="_town"/><coord long="149.2" lat="-33.3"/></placeobj>
            """,
            "_house", "_farm", "_town");

        Assert.Equal(["Wattle Creek", "Long Paddock, Wattle Creek"], stops.Select(stop => stop.Pin.Place.Title));
        Assert.Equal([2, 1], stops.Select(stop => stop.Events.Count));
    }

    [Fact]
    public void One_place_needs_no_map() => Assert.Empty(FindStops(Town, "_town", "_town"));

    [Fact]
    public void A_country_or_county_has_no_pin_and_lends_none_to_a_town_inside_it()
    {
        var stops = FindStops(
            Town + Port + """
            <placeobj handle="_county" id="P5" type="County"><pname value="Wide County"/><coord long="1" lat="1"/></placeobj>
            <placeobj handle="_inside" id="P6" type="Town"><pname value="Unplaced"/><placeref hlink="_county"/></placeobj>
            """,
            "_county", "_inside", "_town", "_port");

        Assert.Equal(["Wattle Creek", "Port Larkin"], stops.Select(stop => stop.Pin.Place.Title));
    }

    [Fact]
    public void A_private_place_gives_no_pin_to_itself_or_places_inside_it()
    {
        var stops = FindStops(
            Town + Port + """
            <placeobj handle="_secret" id="P7" type="Town" priv="1"><pname value="Secret"/><coord long="2" lat="2"/></placeobj>
            <placeobj handle="_shed" id="P8" type="Building"><pname value="Shed"/><placeref hlink="_secret"/></placeobj>
            """,
            "_secret", "_shed", "_town", "_port");

        Assert.Equal(2, stops.Count);
        Assert.DoesNotContain(stops, stop => stop.Pin.Coordinates.Latitude == 2);
    }

    [Fact]
    public void Someone_treated_as_living_has_no_map()
    {
        var site = Build(Town + Port, ["_town", "_port"], hasDied: false);
        Assert.True(site.FindPerson("I1").IsTreatedAsLiving);
        Assert.Empty(LifeMap.FindStops(site.FindPerson("I1").Events));
        Assert.DoesNotContain("life-map", PersonPage.Render(site.FindPerson("I1"), site).ToString());
    }

    [Fact]
    public void Only_pages_with_a_map_load_the_map_scripts()
    {
        var with = Build(Town + Port, ["_town", "_port"]);
        var without = Build(Town, ["_town"]);
        Assert.Contains("assets/scripts/map.js", PersonPage.Render(with.FindPerson("I1"), with).ToString());
        Assert.DoesNotContain("leaflet", PersonPage.Render(without.FindPerson("I1"), without).ToString());
    }

    [Theory]
    [InlineData(6, 6, null)]
    [InlineData(7, 5, "Show all 7 places")]
    public void A_long_list_of_places_shows_only_its_start(int count, int shown, string? button)
    {
        var places = string.Concat(Enumerable.Range(0, count).Select(index => $"""<placeobj handle="_t{index}" id="P{index + 10}" type="Town"><pname value="Town {index}"/><coord long="{index}" lat="1"/></placeobj>"""));
        var site = Build(places, Enumerable.Range(0, count).Select(index => $"_t{index}").ToArray());
        var page = PersonPage.Render(site.FindPerson("I1"), site).ToString();

        Assert.Equal(count, Regex.Count(page, "data-latitude"));
        Assert.Equal(shown, Regex.Count(page.Split("<details class=\"more-places\">")[0], "data-latitude"));
        Assert.Equal(button is not null, page.Contains("more-places"));
        Assert.Contains(button ?? "life-places", page);
    }

    [Fact]
    public void Many_events_in_one_place_show_only_the_first_few()
    {
        var site = Build(Town + Port, ["_port", .. Enumerable.Repeat("_town", 9)]);
        var page = PersonPage.Render(site.FindPerson("I1"), site).ToString();
        Assert.Contains("Show 4 more", page);
        Assert.DoesNotContain("more-places", page);
    }

    [Fact]
    public void A_long_description_still_says_what_happened()
    {
        const string Description = "The battalion marched all night through the pass and dug in above the river before dawn.";
        var site = Build(Town + Port, ["_town", "_port"], description: Description);
        var map = PersonPage.Render(site.FindPerson("I1"), site).ToString().Split("life-places")[1];
        Assert.Contains($"{Description}<span class=\"life-place-separator\"> </span>", map);
        Assert.DoesNotContain("Residence", map.Split("</section>")[0]);
    }

    [Fact]
    public void A_places_page_has_a_map_with_its_own_pin()
    {
        var page = RenderPlace(Town, "P1", "_town");
        Assert.Contains("""data-latitude="-33.28" data-longitude="149.1" data-name="Wattle Creek" """.Trim(), page);
        Assert.Contains("assets/scripts/map.js", page);
        Assert.DoesNotContain("exact spot", page);
    }

    [Fact]
    public void A_house_without_coordinates_shows_its_town_and_says_so()
    {
        var page = RenderPlace(
            Town + """<placeobj handle="_house" id="P3" type="Building"><pname value="Old House"/><placeref hlink="_town"/></placeobj>""",
            "P3",
            "_house");
        Assert.Contains("The map shows Wattle Creek, because the exact spot is not recorded.", page);
        Assert.Contains("""data-latitude="-33.28" data-longitude="149.1" data-name="Wattle Creek" """.Trim(), page);
    }

    [Theory]
    [InlineData("P5")]
    [InlineData("P6")]
    public void A_county_or_a_town_known_only_by_its_county_has_no_map_or_tab(string place)
    {
        var page = RenderPlace(
            """
            <placeobj handle="_county" id="P5" type="County"><pname value="Wide County"/><coord long="1" lat="1"/></placeobj>
            <placeobj handle="_inside" id="P6" type="Town"><pname value="Unplaced"/><placeref hlink="_county"/></placeobj>
            """,
            place,
            "_county", "_inside");
        AssertHasNoMap(page);
    }

    [Fact]
    public void A_place_inside_a_private_one_has_no_map_and_the_private_one_no_page()
    {
        const string Places = """
            <placeobj handle="_secret" id="P7" type="Town" priv="1"><pname value="Secret"/><coord long="2" lat="2"/><placeref hlink="_town"/></placeobj>
            <placeobj handle="_shed" id="P8" type="Building"><pname value="Shed"/><placeref hlink="_secret"/></placeobj>
            """;
        Assert.DoesNotContain(Build(Town + Places, ["_secret", "_shed"]).Places, place => place.GrampsId == "P7");
        AssertHasNoMap(RenderPlace(Town + Places, "P8", "_secret", "_shed"));
    }

    [Fact]
    public void A_place_known_only_from_someone_living_has_no_page() =>
        Assert.Empty(Build(Town, ["_town"], hasDied: false).Places);

    [Theory]
    [InlineData("[{x:0,y:0},{x:100,y:0},{x:10,y:0}]", 38, "[[0,2],[1]]")]
    [InlineData("[{x:0,y:0},{x:5,y:5}]", 0, "[[0],[1]]")]
    [InlineData("[{x:0,y:0},{x:60,y:0},{x:35,y:0}]", 38, "[[0],[1,2]]")]
    [InlineData("[]", 38, "[]")]
    public void Pins_that_would_overlap_are_grouped(string points, int distance, string expected)
    {
        var code = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Site", "assets", "scripts", "pin-groups.js"));
        using var node = Process.Start(new ProcessStartInfo("node", ["-p", $"{code}\nJSON.stringify(groupPins({points}, {distance}))"]) { RedirectStandardOutput = true })!;
        var output = node.StandardOutput.ReadToEnd().Trim();
        node.WaitForExit();
        Assert.Equal(expected, output);
    }

    private static void AssertHasNoMap(string page)
    {
        Assert.DoesNotContain("life-map", page);
        Assert.DoesNotContain("leaflet", page);
        Assert.DoesNotContain("#map", page);
        Assert.DoesNotContain("data-latitude", page);
    }

    private static string RenderPlace(string places, string id, params string[] placeOfEachEvent)
    {
        var site = Build(places, placeOfEachEvent);
        return PlacePage.Render(site.Places.Single(place => place.GrampsId == id), site).ToString();
    }

    private static IReadOnlyList<MapStop> FindStops(string places, params string[] placeOfEachEvent) =>
        LifeMap.FindStops(Build(places, placeOfEachEvent).FindPerson("I1").Events);

    private static PublishedSite Build(string places, string[] placeOfEachEvent, bool hasDied = true, string description = "") => Samples.BuildSite($"""
        <events>
        <event handle="_death" id="E0"><type>Death</type><dateval val="1950"/></event>
        {string.Concat(placeOfEachEvent.Select((place, index) => $"""<event handle="_e{index}" id="E{index + 1}"><type>Residence</type><dateval val="{(hasDied ? 1901 : 1991) + index}"/><place hlink="{place}"/>{(description.Length == 0 ? "" : $"<description>{description}</description>")}</event>"""))}
        </events>
        <people><person handle="_one" id="I1"><gender>M</gender><name type="Birth Name"><first>Arthur</first><surname>Ashford</surname></name>
        {(hasDied ? """<eventref hlink="_death" role="Primary"/>""" : "")}
        {string.Concat(placeOfEachEvent.Select((_, index) => $"""<eventref hlink="_e{index}" role="Primary"/>"""))}
        </person></people>
        <places>{places}</places>
        """);
}
