using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Gramps users often record a child's birth on the parents' family as well as on the child.</summary>
public sealed class ChildEventTests
{
    private readonly PublishedSite site = Samples.ReadWebsiteFamily().Site;

    [Fact]
    public void A_parent_s_page_names_the_child_in_date_order_with_the_parent_s_age()
    {
        var events = site.FindPerson("I0008").Events;

        Assert.Equal(
            [
                (1870, "Birth", null, null),
                (1881, "Immigration", null, 11),
                (1890, "Birth", "Clara Ashford", 20),
                (1890, "Death", "Clara Ashford", 20),
                (1901, "Birth", "Arthur Ashford", 30),
                (1901, "Census", null, 30),
                (1911, "Marriage", null, 41),
                (1948, "Death", null, (int?)77),
            ],
            events.Select(lifeEvent => (lifeEvent.Year!.Value, lifeEvent.Title, lifeEvent.Child?.Name, lifeEvent.Age)));
        Assert.All(events.Where(lifeEvent => lifeEvent.Child is not null), lifeEvent => Assert.Null(lifeEvent.Partner));
        Assert.Equal(1948, events.Single(lifeEvent => lifeEvent.IsDeath).Year);
        Assert.DoesNotContain(events, lifeEvent => lifeEvent.IsAfterDeath);
        Assert.Contains("Birth of <a class=\"person line-1\" href=\"../people/I0001.html\">Arthur Ashford</a>", PageParts.RenderTimeline(events).ToString());
    }

    [Fact]
    public void A_child_s_birth_is_never_taken_for_the_parent_s()
    {
        var father = site.FindPerson("I0010");

        Assert.Equal(["Beatrice Birch"], father.Events.Select(lifeEvent => lifeEvent.Child?.Name));
        Assert.All(father.Events, lifeEvent => Assert.Null(lifeEvent.Age));
    }

    [Fact]
    public void The_family_s_page_names_the_child_and_the_child_s_own_page_does_not()
    {
        Assert.Contains(site.Families.Single(family => family.GrampsId == "F0001").Events, lifeEvent => lifeEvent.Child?.Name == "Arthur Ashford");
        Assert.All(site.FindPerson("I0001").Events, lifeEvent => Assert.NotEqual("Arthur Ashford", lifeEvent.Child?.Name));
    }

    [Fact]
    public void A_place_lists_only_the_child()
    {
        var births = site.Places.SelectMany(place => place.Events).Where(placeEvent => placeEvent.Title == "Birth").ToList();

        Assert.NotEmpty(births);
        Assert.All(births, birth => Assert.Single(birth.People));
    }

    [Fact]
    public void Births_of_living_children_are_only_on_the_family_page_and_private_ones_are_nowhere()
    {
        PublishedEvent[] events = [.. site.FindPerson("I0001").Events, .. site.FindPerson("I0002").Events];

        Assert.All(events, lifeEvent => Assert.Null(lifeEvent.Child));
        Assert.Equal(["Frank Ashford"], site.Families.Single(family => family.GrampsId == "F0006").Events.Select(lifeEvent => lifeEvent.Child?.Name).OfType<string>());
    }

    [Theory]
    [InlineData("", "", "Birth", "Carl Child")]
    [InlineData("priv=\"1\"", "", null, null)]
    [InlineData("", "priv=\"1\"", null, null)]
    public void A_private_link_to_the_child_hides_the_event(string linkToFamily, string linkToBirth, string? expectedTitle, string? expectedChild)
    {
        var built = Build($"""<childref hlink="_child" {linkToFamily}/>""", $"""<eventref hlink="_birth" role="Primary" {linkToBirth}/>""");

        var birth = built.FindPerson("I1").Events.SingleOrDefault(lifeEvent => lifeEvent.Year == 1820);
        var onFamilyPage = built.Families.SelectMany(family => family.Events).SingleOrDefault();
        Assert.Equal((expectedTitle, expectedChild), (birth?.Title, birth?.Child?.Name));
        Assert.Equal((expectedTitle, expectedChild), (onFamilyPage?.Title, onFamilyPage?.Child?.Name));
    }

    [Fact]
    public void A_birth_that_no_child_has_is_not_given_to_the_partner()
    {
        var built = Build("""<childref hlink="_child"/>""", "");

        var birth = built.FindPerson("I1").Events.Single(lifeEvent => lifeEvent.Year == 1820);
        Assert.Equal(("Birth of a child", null), (birth.Title, birth.Partner));
    }

    private static PublishedSite Build(string childLink, string birthLink)
    {
        return Samples.BuildSite($"""
            <events>
            <event handle="_birth" id="E1"><type>Birth</type><dateval val="1820"/></event>
            <event handle="_death" id="E2"><type>Death</type><dateval val="1860"/></event>
            <event handle="_childdeath" id="E3"><type>Death</type><dateval val="1880"/></event>
            </events>
            <people>
            <person handle="_father" id="I1"><gender>M</gender><name type="Birth Name"><first>Fred</first><surname>Child</surname></name><eventref hlink="_death" role="Primary"/></person>
            <person handle="_mother" id="I2"><gender>F</gender><name type="Birth Name"><first>Mary</first><surname>Mott</surname></name><eventref hlink="_death" role="Primary"/></person>
            <person handle="_child" id="I3"><gender>M</gender><name type="Birth Name"><first>Carl</first><surname>Child</surname></name>{birthLink}<eventref hlink="_childdeath" role="Primary"/></person>
            </people>
            <families><family handle="_f" id="F1"><father hlink="_father"/><mother hlink="_mother"/><eventref hlink="_birth" role="Family"/>{childLink}</family></families>
            """);
    }
}
