using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Leo and Mia are married and have a daughter, Nia. All three are living unless a test says otherwise.</summary>
public sealed class LivingFamilyEventTests
{
    [Fact]
    public void A_living_couple_s_page_has_only_the_years_of_births_adoptions_and_marriages()
    {
        var site = Build();
        var family = Assert.Single(site.Families);

        Assert.Equal(
            [("Marriage", null, 1985, "1985"), ("Birth", "Nia Long", 1990, "1990"), ("Adopted", "Nia Long", 1999, "In or after 1999")],
            family.Events.Select(lifeEvent => (lifeEvent.Title, lifeEvent.Child?.Name, lifeEvent.Year!.Value, lifeEvent.Date!.Capitalised)));
        Assert.Equal(new PublishedMarriage(new SingleYear(1985, IsAbout: false), Town: null), family.Marriage);

        var page = FamilyPage.Render(family, site).ToString();
        foreach (var hidden in new[] { "March", "June", "Secret", "Register", "July", "Divorce", "2001" })
        {
            Assert.DoesNotContain(hidden, page);
        }
    }

    [Fact]
    public void The_events_are_nowhere_else()
    {
        var site = Build();

        Assert.All(site.People, person => Assert.Empty(person.Events));
        Assert.All(site.People, person => Assert.Null(person.Link.Dates));
        Assert.Empty(site.Places);
        Assert.Empty(site.Sources);
    }

    [Theory]
    [InlineData("event")]
    [InlineData("link from family")]
    [InlineData("link from child")]
    public void A_birth_that_is_private_in_any_way_is_left_out(string whatIsPrivate) =>
        Assert.Equal(["Marriage", "Adopted"], Assert.Single(Build(whatIsPrivate).Families).Events.Select(lifeEvent => lifeEvent.Title));

    [Theory]
    [InlineData("link to child")]
    [InlineData("child")]
    public void Nothing_about_a_private_child_is_shown(string whatIsPrivate) =>
        Assert.Equal(["Marriage"], Assert.Single(Build(whatIsPrivate).Families).Events.Select(lifeEvent => lifeEvent.Title));

    [Fact]
    public void Nothing_is_shown_if_a_partner_is_private()
    {
        var family = Assert.Single(Build("partner").Families);

        Assert.Empty(family.Events);
        Assert.Null(family.Marriage);
    }

    /// <summary>The birth comes last in its year, because its place among full dates would hint at the month.</summary>
    [Fact]
    public void A_living_child_of_a_couple_who_have_died_is_listed_after_the_years_other_events()
    {
        var family = Assert.Single(Build(parentsHaveDied: true, marriage: "1990-12-30").Families);

        var eventsOfYear = family.Events.Where(lifeEvent => lifeEvent.Year == 1990).ToList();
        Assert.Equal(["30 December 1990", "1990"], eventsOfYear.Select(lifeEvent => lifeEvent.Date!.Words));
        Assert.Equal("Nia Long", eventsOfYear[1].Child?.Name);
        Assert.Equal(family.Events.ToList().IndexOf(eventsOfYear[0]) + 1, family.Events.ToList().IndexOf(eventsOfYear[1]));
    }

    [Theory]
    [InlineData("14 March 1990", "1990")]
    [InlineData("about March 1990", "about 1990")]
    [InlineData("before 14 March 1990", "in or before 1990")]
    [InlineData("after 1990", "after 1990")]
    [InlineData("between 1950 and 1960 (est.)", "between 1950 and 1960 (est.)")]
    [InlineData("from 3 May to 5 May 1990", null)]
    [InlineData("1990-03-14", null)]
    [InlineData("14/3/1990", null)]
    [InlineData("14th Mar 1990", null)]
    [InlineData("Easter 1990", null)]
    [InlineData("before", null)]
    public void A_day_or_month_never_remains(string date, string? expected) => Assert.Equal(expected, PublishedDate.OfYearOnly(SampleDates.ReadFromGramps(date))?.Words);

    private static PublishedSite Build(string whatIsPrivate = "", bool parentsHaveDied = false, string marriage = "1985-06-08")
    {
        var death = parentsHaveDied ? """<eventref hlink="_death" role="Primary"/>""" : "";
        const string details = """<place hlink="_p"/><description>Secret description</description><noteref hlink="_n"/><citationref hlink="_cite"/>""";
        return Samples.BuildSite($"""
            <events>
            <event handle="_marriage" id="E1"><type>Marriage</type><dateval val="{marriage}"/>{details}</event>
            <event handle="_birth" id="E2" {PrivateIf("event")}><type>Birth</type><dateval val="1990-03-14"/>{details}</event>
            <event handle="_adopted" id="E3"><type>Adopted</type><dateval val="1999-07-09" type="after"/></event>
            <event handle="_divorce" id="E4"><type>Divorce</type><dateval val="2001"/></event>
            <event handle="_death" id="E5"><type>Death</type><dateval val="2010"/></event>
            </events>
            <people>
            <person handle="_leo" id="I1"><gender>M</gender><name type="Birth Name"><first>Leo</first><surname>Long</surname></name>{death}</person>
            <person handle="_mia" id="I2" {PrivateIf("partner")}><gender>F</gender><name type="Birth Name"><first>Mia</first><surname>Mott</surname></name>{death}</person>
            <person handle="_nia" id="I3" {PrivateIf("child")}><gender>F</gender><name type="Birth Name"><first>Nia</first><surname>Long</surname></name><eventref hlink="_birth" role="Primary" {PrivateIf("link from child")}/><eventref hlink="_adopted" role="Primary"/></person>
            </people>
            <families><family handle="_f" id="F1"><father hlink="_leo"/><mother hlink="_mia"/>
            <eventref hlink="_divorce" role="Family"/><eventref hlink="_birth" role="Family" {PrivateIf("link from family")}/><eventref hlink="_adopted" role="Family"/><eventref hlink="_marriage" role="Family"/>
            <childref hlink="_nia" {PrivateIf("link to child")}/></family></families>
            <citations><citation handle="_cite" id="C1"><page>Register page</page><sourceref hlink="_s"/></citation></citations>
            <sources><source handle="_s" id="S1"><stitle>Register</stitle></source></sources>
            <places><placeobj handle="_p" id="P1" type="Town"><pname value="Secret Town"/></placeobj></places>
            <notes><note handle="_n" id="N1" type="General"><text>Secret note</text></note></notes>
            """);

        string PrivateIf(string part) => part == whatIsPrivate ? "priv=\"1\"" : "";
    }
}
