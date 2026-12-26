using System.Text;
using Forebears.Generator.Gramps;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;

namespace Forebears.Generator.Tests;

public class FamilyListTests
{
    [Theory]
    [InlineData("<dateval val='1884'/>", "<dateval val='1950'/>", "1884 to 1950")]
    [InlineData("<dateval val='1884' type='about'/>", "<dateval val='1950'/>", "About 1884 to 1950")]
    [InlineData("<daterange start='1881' stop='1900' quality='calculated'/>", "<daterange start='1949' stop='1958' quality='calculated'/>", "Born 1881 to 1900 (est.), died 1949 to 1958 (est.)")]
    [InlineData("<dateval val='1884-07-30'/>", "<daterange start='1944' stop='1954' quality='calculated'/>", "Born 30 July 1884, died 1944 to 1954 (est.)")]
    [InlineData("<dateval val='1884' quality='estimated'/>", "<dateval val='1950'/>", "Born 1884 (est.), died 1950")]
    [InlineData("<daterange start='1881' stop='1883'/>", "", "Born 1881 to 1883")]
    [InlineData("", "<dateval val='1950' type='after' quality='estimated'/>", "Died after 1950 (est.)")]
    [InlineData("<dateval val='1890' quality='estimated'/>", "<dateval val='1890' quality='estimated'/>", "Born and died 1890 (est.)")]
    public void Life_dates_are_short_and_mark_each_estimate(string birth, string death, string expected)
    {
        var site = Build(Child("I3", "Ann", birth, death));

        Assert.Equal(expected, site.People.Single(person => person.Link.GrampsId == "I3").Link.Dates);
    }

    [Fact]
    public void Children_are_in_birth_order_wherever_they_are_listed()
    {
        var site = Build(
            Child("I3", "Late", "<dateval val='1890-05-01'/>"),
            Child("I4", "Undated", ""),
            Child("I5", "Living", "<dateval val='1990'/>", null),
            Child("I6", "Early", "<dateval val='1880'/>"),
            Child("I7", "Hidden", "<dateval val='1870'/>", birthPrivacy: "priv='1'"),
            Child("I8", "About", "<dateval val='1885' type='about'/>"),
            Child("I9", "Same", "<dateval val='1890-02-01'/>"));

        string[] expected = ["Early", "About", "Same", "Late", "Undated", "Living", "Hidden"];
        Assert.Equal(expected, FirstNames(site.People.Single(person => person.Link.GrampsId == "I1").Couples.Single().Children));
        Assert.Equal(expected, FirstNames(site.Families.Single().Children));
        Assert.Equal(expected.Where(name => name != "Late"), FirstNames(site.People.Single(person => person.Link.GrampsId == "I3").Siblings));
    }

    private static IEnumerable<string> FirstNames(IEnumerable<PersonLink> people) => people.Select(person => person.Name.Split(' ')[0]);

    /// <param name="death">Null for a living person.</param>
    private static (string Id, string Events, string Person) Child(
        string id, string name, string birth, string? death = "<dateval val='1950'/>", string birthPrivacy = "") => (
        id,
        $"<event handle='_b{id}' id='B{id}' {birthPrivacy}><type>Birth</type>{birth}</event>"
            + (death is null ? "" : $"<event handle='_d{id}' id='D{id}'><type>Death</type>{death}</event>"),
        $"<person handle='_{id}' id='{id}'><gender>U</gender><name type='Birth Name'><first>{name}</first><surname>Test</surname></name>"
            + $"<eventref hlink='_b{id}' role='Primary'/>{(death is null ? "" : $"<eventref hlink='_d{id}' role='Primary'/>")}</person>");

    private static PublishedSite Build(params (string Id, string Events, string Person)[] children)
    {
        var parents = new[] { Child("I1", "Fred", "", "<dateval val='1900'/>"), Child("I2", "Mary", "", "<dateval val='1900'/>") };
        var everyone = parents.Concat(children).ToList();
        var xml = $"""
            <database xmlns="http://gramps-project.org/xml/1.7.1/">
            <events>{string.Concat(everyone.Select(person => person.Events))}</events>
            <people>{string.Concat(everyone.Select(person => person.Person))}</people>
            <families><family handle="_f" id="F1"><father hlink="_I1"/><mother hlink="_I2"/>{string.Concat(children.Select(child => $"<childref hlink='_{child.Id}'/>"))}</family></families>
            </database>
            """;
        var settings = TreeBuilder.Settings with
        {
            Branches = TreeBuilder.Settings.Branches.Select(branch => branch with { StartingPersonGrampsId = "I1" }).ToList(),
            DefaultPersonGrampsId = "I1",
        };
        return ReportData.Create(GrampsXmlReader.Read(new MemoryStream(Encoding.UTF8.GetBytes(xml))), settings, new DateOnly(2026, 1, 1)).Site;
    }
}
