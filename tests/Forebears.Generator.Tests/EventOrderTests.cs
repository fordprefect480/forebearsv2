using Forebears.Generator.Publishing;

namespace Forebears.Generator.Tests;

/// <summary>The owner arranges events in Gramps, and their pages keep that order.</summary>
public sealed class EventOrderTests
{
    [Theory]
    [InlineData("1901 1920 1950", "1930 1910", "1901 +1910 1920 +1930 1950")]
    [InlineData("1901 1920", "1920", "1901 1920 +1920")]
    [InlineData("2001 1990", "1990", "2001 1990 +1990")]
    [InlineData("1920 ? 1950", "1930", "1920 +1930 ? 1950")]
    [InlineData("1920 1950", "? 1960", "1920 1950 +1960 +?")]
    [InlineData("", "1930 1910", "+1910 +1930")]
    // Something added to the end of the list and never moved
    [InlineData("1901 1984 1916", "1925", "1901 +1925 1984 1916")]
    // Something that the owner put first
    [InlineData("1843 1826 1850", "1860 1847", "1843 1826 +1847 1850 +1860")]
    public void Added_events_fit_in_by_date_and_the_others_never_move(string ordered, string added, string expected)
    {
        var merged = EventOrder.Merge(
            ordered.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            added.Split(' ').Select(year => $"+{year}"),
            year => int.TryParse(year.TrimStart('+'), out var number) ? number : (int?)null);

        Assert.Equal(expected, string.Join(" ", merged));
    }

    [Fact]
    public void A_person_s_events_keep_their_order_from_birth_to_death_and_after_it()
    {
        var site = Build(
            person: ["_probate", "_late", "_early", "_death", "_cause", "_birth", "_undated", "_burial", "_wifes"],
            family: ["_marriage"]);

        // The marriage is from 1875. It could go before the census of 1881 or after the occupation of 1870, and the first place wins.
        Assert.Equal(
            ["Birth", "Marriage", "Census", "Occupation", "Residence", "Probate", "Death", "Cause Of Death", "Probate", "Burial"],
            site.FindPerson("I1").Events.Select(lifeEvent => lifeEvent.Title));
    }

    [Fact]
    public void A_family_s_events_keep_their_order()
    {
        var site = Build(person: ["_birth", "_death"], family: ["_late", "_marriage", "_early"]);

        Assert.Equal(["Census", "Marriage", "Occupation"], site.Families.Single().Events.Select(lifeEvent => lifeEvent.Title));
    }

    private static PublishedSite Build(string[] person, string[] family)
    {
        static string Refer(string[] handles, string role) => string.Concat(handles.Select(handle => $"<eventref hlink=\"{handle}\" role=\"{role}\"/>"));
        static string Event(string handle, string type, string? date) =>
            $"<event handle=\"{handle}\" id=\"E{handle}\"><type>{type}</type>{(date is null ? "" : $"<dateval val=\"{date}\"/>")}</event>";
        return Samples.BuildSite($"""
            <events>
            {Event("_birth", "Birth", "1850")}{Event("_early", "Occupation", "1870")}{Event("_marriage", "Marriage", "1875")}
            {Event("_late", "Census", "1881")}{Event("_undated", "Residence", null)}{Event("_death", "Death", "1900")}
            {Event("_burial", "Burial", "1900-02-01")}{Event("_probate", "Probate", "1901")}{Event("_cause", "Cause Of Death", "1900")}{Event("_wifes", "Probate", "1890")}{Event("_birth2", "Birth", "1851")}{Event("_death2", "Death", "1910")}
            </events>
            <people>
            <person handle="_a" id="I1"><gender>M</gender><name type="Birth Name"><first>Abe</first><surname>Old</surname></name>{Refer(person, "Primary")}</person>
            <person handle="_b" id="I2"><gender>F</gender><name type="Birth Name"><first>Bea</first><surname>New</surname></name>{Refer(["_birth2", "_death2"], "Primary")}</person>
            </people>
            <families><family handle="_f" id="F1"><father hlink="_a"/><mother hlink="_b"/>{Refer(family, "Family")}</family></families>
            """);
    }
}
