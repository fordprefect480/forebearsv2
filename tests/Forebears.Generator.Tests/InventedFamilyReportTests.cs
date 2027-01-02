using System.Text.RegularExpressions;
using Forebears.Generator.Model;
using Forebears.Generator.Reporting;

namespace Forebears.Generator.Tests;

/// <summary>Expected results were worked out by hand from the invented family, not copied from the program.</summary>
public class InventedFamilyReportTests
{
    private readonly ReportData data = Samples.Read("invented-family");

    [Theory]
    [InlineData(0, 8, 3, 4, "1 5 6 8 9 13 14 15 16 17 18 19 21 23 29")]
    [InlineData(1, 2, 4, 2, "2 5 6 10 11 21 23 29")]
    [InlineData(2, 4, 3, 0, "3 5 7 12 20 25 27")]
    [InlineData(3, 4, 3, 0, "4 5 7 20 25 26 27")]
    public void Branch_members(int branchIndex, int tagged, int inheritedOnly, int throughPartner, string expectedPeople)
    {
        var branch = data.Settings.Branches[branchIndex];
        var members = data.Tree.People.Where(person => data.Memberships[person].AllBranches.Contains(branch));

        Assert.Equal(expectedPeople, Numbers(members.Select(person => person.GrampsId)));
        Assert.Contains($"| {tagged} | {inheritedOnly} | {throughPartner} | {tagged + inheritedOnly + throughPartner} |", BranchRow(branch.DisplayName));
    }

    [Theory]
    [InlineData("## People in no branch", "22 24 28 30 31")]
    [InlineData("### Born recently enough to be living", "5 6 7 18 19 20 23 24 30")]
    [InlineData("### No birth date, and the estimate is recent enough", "21")]
    [InlineData("### Not enough evidence, so treated as living", "22 28")]
    [InlineData("### Dates conflict, so treated as living", "")]
    [InlineData("### Only a private record", "10")]
    [InlineData("### Only a probate record", "14")]
    [InlineData("### Only an estimated birth date", "9 31")]
    [InlineData("## Likely tagging gaps", "20 23 25 27")]
    [InlineData("## Worth checking", "16 19 31")]
    public void Report_sections_list_the_right_people(string heading, string expectedPeople)
    {
        var listed = Section(heading).Where(line => line.StartsWith("- ")).Select(line => Regex.Match(line, @"I\d{4}").Value).ToList();

        Assert.Equal(expectedPeople, Numbers(listed));
        Assert.Contains($"{heading} ({listed.Count})", ReportWriter.WriteReport(data));
    }

    [Fact]
    public void Records_to_fix_cover_the_sponsored_child_and_the_islamic_date()
    {
        var lines = Section("## Relationships, dates and references to fix").Where(line => line.StartsWith("- ")).ToList();

        Assert.Equal(3, lines.Count);
        Assert.Equal(2, lines.Count(line => line.Contains("Simon Vale") && line.Contains("Sponsored")));
        Assert.Single(lines, line => line.Contains("Islamic"));
    }

    [Fact]
    public void Links_to_events_that_are_not_shown_are_listed()
    {
        var will = new LifeEvent("E1", "Will", null, IsPrivate: false);
        var tree = data.Tree with { SkippedEventLinks = [new SkippedEventLink("Person I0001", will, "Unknown")] };

        Assert.Contains("- Person I0001: Will event E1, role \"Unknown\"", ReportWriter.WriteReport(ReportData.Create(tree, data.Settings, data.Today)));
    }

    [Fact]
    public void Missing_tags_are_warned_about()
    {
        var treeWithoutTags = data.Tree with { TagNames = new HashSet<string>() };

        Assert.Equal(4, ReportData.Create(treeWithoutTags, data.Settings, data.Today).Warnings.Count);
        Assert.Empty(data.Warnings);
    }

    private string BranchRow(string branchName) =>
        ReportWriter.WriteReport(data).Split('\n').Single(line => line.StartsWith($"| {branchName} "));

    private IEnumerable<string> Section(string heading) => ReportWriter.WriteReport(data)
        .Split('\n')
        .SkipWhile(line => !line.StartsWith(heading + " ("))
        .Skip(1)
        .TakeWhile(line => !line.StartsWith('#'));

    private static string Numbers(IEnumerable<string> grampsIds) =>
        string.Join(" ", grampsIds.Select(id => int.Parse(id[1..])).Order());
}
