using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

public class PlaceNameTests
{
    private const string Places = """
        <placeobj handle="_uk" id="P1" type="Country"><pname value="United Kingdom"/></placeobj>
        <placeobj handle="_england" id="P2" type="Country"><pname value="England"/><placeref hlink="_uk"/></placeobj>
        <placeobj handle="_county" id="P3" type="County"><pname value="Lancashire"/><placeref hlink="_england"/></placeobj>
        <placeobj handle="_city" id="P4" type="City"><pname value="Manchester"/><placeref hlink="_county"/></placeobj>
        <placeobj handle="_suburb" id="P5" type="Neighborhood"><pname value="Gorton"/><placeref hlink="_city"/></placeobj>
        <placeobj handle="_street" id="P6" type="Street"><pname value="Nut Street"/><placeref hlink="_suburb"/></placeobj>
        <placeobj handle="_house" id="P7" type="Number"><pname value="8"/><coord long="-2.17" lat="53.46"/><placeref hlink="_street"/></placeobj>
        <placeobj handle="_house_without_type" id="P12" type="Unknown"><pname value="10"/><placeref hlink="_street"/></placeobj>
        <placeobj handle="_country" id="P8" type="Country"><pname value="New Zealand"/></placeobj>
        <placeobj handle="_town" id="P9" type="Town"><pname value="Ashburton"/><placeref hlink="_country"/></placeobj>
        <placeobj handle="_secret" id="P10" type="Town" priv="1"><pname value="Secret"/><placeref hlink="_country"/></placeobj>
        <placeobj handle="_farm" id="P11" type="Farm"><pname value="Hill Farm"/><placeref hlink="_secret"/></placeobj>
        """;

    [Theory]
    [InlineData("_house", "8 Nut Street, Manchester", "Gorton, Manchester, Lancashire, England, United Kingdom", "England")]
    [InlineData("_street", "Nut Street, Manchester", "Gorton, Manchester, Lancashire, England, United Kingdom", "England")]
    [InlineData("_suburb", "Gorton, Manchester", "Manchester, Lancashire, England, United Kingdom", "England")]
    [InlineData("_city", "Manchester, Lancashire", "Lancashire, England, United Kingdom", "England")]
    [InlineData("_town", "Ashburton, New Zealand", "New Zealand", "New Zealand")]
    [InlineData("_uk", "United Kingdom", null, "United Kingdom")]
    [InlineData("_farm", "Hill Farm", null, null)]
    public void Short_names_keep_the_street_and_the_town_and_nothing_private(string place, string shortName, string? around, string? country)
    {
        var name = FindEvents(place).Single().PlaceName!;

        Assert.Equal((shortName, around, country), (name.Short, name.Around, name.Country));
    }

    [Fact]
    public void A_short_name_gives_the_country_only_when_it_changes()
    {
        var html = TimelineParts.Render(FindEvents("_house", "_suburb", "_town", "_street").Select(lifeEvent => lifeEvent with { Kind = EventKind.Census, Title = "Census" }).ToList()).ToString();

        var names = html.Split("<span class=\"on-phones\">").Skip(1).Select(part => part.Split("</span>")[0]);
        Assert.Equal(["8 Nut Street, Manchester, England", "Gorton, Manchester", "Nut Street, Manchester, England"], names);
        Assert.Contains("<span class=\"on-larger-screens\">8 Nut Street, Gorton, Manchester, Lancashire, England, United Kingdom</span>", html);
        // The short name is the same as the full one.
        Assert.Contains("<a href=\"../places/P9.html\">Ashburton, New Zealand</a>", html);
    }

    [Fact]
    public void A_home_with_nothing_else_recorded_is_named_by_its_place()
    {
        var home = FindEvents("_suburb").Single();

        var html = TimelineParts.Render([home, home with { Description = "Rooms above the shop" }]).ToString();

        Assert.Contains("<h3 class=\"event-title\"><a href=\"../places/P5.html\">Gorton<span class=\"on-phones\">, Manchester, England</span></a> <span class=\"title-around on-larger-screens\">Manchester, Lancashire, England, United Kingdom</span></h3>", html);
        Assert.Contains("<p class=\"event-when\"><span class=\"event-type\">Residence</span></p>", html);
        Assert.Contains("<h3 class=\"event-title\">Rooms above the shop</h3>", html);
        Assert.Single(html.Split("class=\"event-place\"").Skip(1));
    }

    [Fact]
    public void A_house_number_keeps_its_street_on_its_own_page_its_street_s_page_and_the_map()
    {
        var site = BuildSiteWithHomes("_house", "_house_without_type");

        Assert.Equal("8 Nut Street", site.Places.Single(place => place.GrampsId == "P7").Name);
        Assert.Equal(["10 Nut Street", "8 Nut Street"], site.Places.Single(place => place.GrampsId == "P6").PlacesWithin.Select(place => place.Title));
        Assert.Equal("8 Nut Street, Gorton, Manchester, Lancashire, England, United Kingdom", site.Places.Single(place => place.GrampsId == "P7").Pin!.Place.Title);
    }

    private const string PlacesThatChanged = """
        <placeobj handle="_old" id="P20" type="Country"><pname value="Old Kingdom"/></placeobj>
        <placeobj handle="_new" id="P21" type="Country"><pname value="New Republic"/></placeobj>
        <placeobj handle="_port" id="P22" type="Town">
        <pname value="Port Regent"><dateval val="1918" type="before"/></pname><pname value="Port Liberty"/>
        <placeref hlink="_old"><datespan start="1850" stop="1917"/></placeref><placeref hlink="_new"><dateval val="1918" type="from"/></placeref>
        </placeobj>
        <placeobj handle="_quay" id="P23" type="Street"><pname value="Long Quay"/><placeref hlink="_port"/></placeobj>
        """;

    [Theory]
    [InlineData("""<dateval val="1900-05-03"/>""", "Long Quay, Port Regent, Old Kingdom")]
    [InlineData("""<dateval val="1900" type="about"/>""", "Long Quay, Port Regent, Old Kingdom")]
    [InlineData("""<dateval val="1930"/>""", "Long Quay, Port Liberty, New Republic")]
    [InlineData("", "Long Quay, Port Liberty, New Republic")]
    public void A_place_has_the_names_it_had_at_the_time(string date, string expected)
    {
        var site = BuildSite(PlacesThatChanged, $"""<event handle="_e" id="E1"><type>Residence</type>{date}<place hlink="_quay"/></event>""");

        Assert.Equal(expected, Assert.Single(site.FindPerson("I1").Events, lifeEvent => lifeEvent.Title == "Residence").Place!.Title);
        // Its page, and those around it, say how things are now.
        Assert.Equal(["Port Liberty", "New Republic"], site.Places.Single(place => place.GrampsId == "P23").EnclosedBy.Select(place => place.Title));
        Assert.All(site.Places.SelectMany(place => place.EnclosedBy), link => Assert.Contains(site.Places, place => place.Page == link));
    }

    [Theory]
    // Gramps itself takes a year to mean only 1 January, and would leave the town out of the first two.
    [InlineData("1941-06-09", "Camp, Ashburton")]
    [InlineData("1950", "Camp, Ashburton")]
    [InlineData("1941-01-01", "Camp, Ashburton")]
    public void The_larger_place_is_kept_if_its_date_gives_only_a_year_or_does_not_fit(string date, string expected)
    {
        var site = BuildSite(
            """
            <placeobj handle="_town" id="P1" type="Town"><pname value="Ashburton"/></placeobj>
            <placeobj handle="_camp" id="P2" type="Building"><pname value="Camp"/><placeref hlink="_town"><dateval val="1941"/></placeref></placeobj>
            """,
            $"""<event handle="_e" id="E1"><type>Residence</type><dateval val="{date}"/><place hlink="_camp"/></event>""");

        Assert.Equal(expected, site.FindPerson("I1").Events.Single(lifeEvent => lifeEvent.Title == "Residence").Place!.Title);
    }

    [Fact]
    public void Places_inside_each_other_do_not_go_round_for_ever()
    {
        var site = BuildSite(
            """
            <placeobj handle="_a" id="P1" type="Town"><pname value="Ayton"/><placeref hlink="_b"><dateval val="1900" type="after"/></placeref></placeobj>
            <placeobj handle="_b" id="P2" type="Town"><pname value="Beeton"/><placeref hlink="_a"/></placeobj>
            """,
            """<event handle="_e" id="E1"><type>Residence</type><dateval val="1910"/><place hlink="_b"/></event>""");

        Assert.Equal("Beeton, Ayton", site.FindPerson("I1").Events.Single(lifeEvent => lifeEvent.Title == "Residence").Place!.Title);
    }

    [Theory]
    [InlineData("House of Nia Long", "Oak House")]
    [InlineData("Oak House", "House of Nia Long")]
    public void A_place_is_left_out_if_its_name_then_or_now_names_someone_living(string then, string now)
    {
        var site = BuildSite(
            $"""<placeobj handle="_p" id="P1" type="Building"><pname value="{then}"><dateval val="1910" type="before"/></pname><pname value="{now}"/></placeobj>""",
            """<event handle="_e" id="E1"><type>Residence</type><dateval val="1905"/><place hlink="_p"/></event>""",
            """<person handle="_nia" id="I2"><gender>F</gender><name type="Birth Name"><first>Nia</first><surname>Long</surname></name></person>""");

        Assert.Null(site.FindPerson("I1").Events.Single(lifeEvent => lifeEvent.Title == "Residence").Place);
        Assert.Empty(site.Places);
    }

    [Fact]
    public void A_comma_in_a_place_s_own_name_does_not_split_it_on_the_map()
    {
        var site = BuildSite(
            """
            <placeobj handle="_a" id="P1" type="Town"><pname value="Little Marlow, Lower End"/><coord long="1" lat="1"/><placeref hlink="_c"/></placeobj>
            <placeobj handle="_b" id="P2" type="Town"><pname value="Ashburton"/><coord long="2" lat="2"/></placeobj>
            <placeobj handle="_c" id="P3" type="Country"><pname value="England"/></placeobj>
            """,
            """
            <event handle="_e" id="E1"><type>Residence</type><dateval val="1905"/><place hlink="_a"/></event>
            <event handle="_f" id="E2"><type>Residence</type><dateval val="1906"/><place hlink="_b"/></event>
            """);

        Assert.Contains(">Little Marlow, Lower End</a> <span class=\"life-place-around\">England</span>", LifeMapParts.Render(site.FindPerson("I1")).ToString());
    }

    private static IReadOnlyList<PublishedEvent> FindEvents(params string[] places) =>
        BuildSiteWithHomes(places).FindPerson("I1").Events.Where(lifeEvent => lifeEvent.Title == "Residence").ToList();

    private static PublishedSite BuildSiteWithHomes(params string[] places) => Samples.BuildSite($"""
        <events>
        <event handle="_death" id="E0"><type>Death</type><dateval val="1950"/></event>
        {string.Concat(places.Select((place, index) => $"""<event handle="_e{index}" id="E{index + 1}"><type>Residence</type><dateval val="{1901 + index}"/><place hlink="{place}"/></event>"""))}
        </events>
        <people><person handle="_one" id="I1"><gender>M</gender><name type="Birth Name"><first>Arthur</first><surname>Ashford</surname></name>
        <eventref hlink="_death" role="Primary"/>
        {string.Concat(places.Select((_, index) => $"""<eventref hlink="_e{index}" role="Primary"/>"""))}
        </person></people>
        <places>{Places}</places>
        """);

    private static PublishedSite BuildSite(string places, string events, string otherPeople = "") => Samples.BuildSite($"""
        <events><event handle="_death" id="E0"><type>Death</type><dateval val="1950"/></event>{events}</events>
        <people><person handle="_one" id="I1"><gender>M</gender><name type="Birth Name"><first>Arthur</first><surname>Ashford</surname></name>
        <eventref hlink="_death" role="Primary"/>
        {string.Concat(new[] { "_e", "_f" }.Where(handle => events.Contains($"\"{handle}\"")).Select(handle => $"""<eventref hlink="{handle}" role="Primary"/>"""))}
        </person>{otherPeople}</people>
        <places>{places}</places>
        """);
}
