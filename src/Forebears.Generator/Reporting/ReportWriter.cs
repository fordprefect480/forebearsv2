using System.Globalization;
using System.Text;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Rules;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Reporting;

/// <summary>Writes the owner's report as Markdown, and a short summary for the console.</summary>
public static class ReportWriter
{
    private static readonly (LivingStatusReason Reason, string Heading)[] LivingHeadings =
    [
        (LivingStatusReason.BornRecently, "Born recently enough to be living"),
        (LivingStatusReason.EstimatedBornRecently, "No birth date, and the estimate is recent enough"),
        (LivingStatusReason.NotEnoughEvidence, "Not enough evidence, so treated as living"),
        (LivingStatusReason.ConflictingEvidence, "Dates conflict, so treated as living"),
    ];

    public static string WriteSummary(ReportData data)
    {
        var summary = new StringBuilder();
        summary.AppendLine($"People: {data.Tree.People.Count}. Families: {data.Tree.Families.Count}. Events: {data.Tree.EventCount}.");
        foreach (var branch in data.Settings.Branches)
        {
            summary.AppendLine($"{branch.DisplayName}: {CountMembers(data, branch).Total}");
        }

        summary.AppendLine($"In no branch: {data.PeopleWithoutBranch.Count()}");
        summary.AppendLine($"Treated as living: {data.LivingPeople.Count()}");
        summary.AppendLine($"Likely tagging gaps: {data.TaggingGaps.Likely.Count}. Worth checking: {data.TaggingGaps.WorthChecking.Count}.");
        summary.AppendLine($"Left out of the website: {data.Site.Withheld.Count(item => item.IsLeftOut)} photos, notes and shared events");
        summary.AppendLine($"Shared events that leave someone unnamed: {data.Site.Withheld.Count(item => item.Kind == WithheldKind.UnnamedAtSharedEvent)}");
        summary.AppendLine($"Sources shown that name someone living or private: {data.Site.Withheld.Count(item => item.Kind == WithheldKind.ShownSourceTitle)}");
        summary.AppendLine($"Citations shown that name someone living or private: {data.Site.Withheld.Count(item => item.Kind == WithheldKind.ShownCitationTitle)}");
        summary.AppendLine($"Links to events not shown because of their role: {data.Tree.SkippedEventLinks.Count}");
        summary.AppendLine($"Records to fix: {RecordsToFix(data).Count()}");
        foreach (var warning in data.Warnings)
        {
            summary.AppendLine($"WARNING: {warning}");
        }

        return summary.ToString();
    }

    public static string WriteReport(ReportData data)
    {
        var report = new StringBuilder();
        report.AppendLine("# Family tree report");
        report.AppendLine();
        report.AppendLine("**Private.** This report includes living people and private records. Do not share, publish or commit it.");
        report.AppendLine();

        WriteOverview(report, data);
        WriteBranches(report, data);
        WriteList(report, "## People in no branch", "They appear only under \"Everyone\".", data.PeopleWithoutBranch.Select(NameOf));
        WriteLivingPeople(report, data);
        WriteUncertainDeaths(report, data);
        WriteWithheldItems(report, data);
        WriteList(report, "## Likely tagging gaps", null, data.TaggingGaps.Likely.Select(DescribeGap));
        WriteList(report, "## Worth checking", "These may be correct as they are.", data.TaggingGaps.WorthChecking.Select(DescribeGap));
        WriteList(
            report,
            "## Links to events not shown because of their role",
            "An event is on a person's page only if their role in it is Primary, and on a family's only if it is Family or Primary. That is right for a witness. If one of these was a main participant, change their role in Gramps.",
            data.Tree.SkippedEventLinks.Select(link => Escape($"{link.Owner}: {link.Event.Type} event {link.Event.GrampsId}, role \"{link.Role}\"")));
        WriteList(report, "## Relationships, dates and references to fix", null, RecordsToFix(data).Select(Escape));

        return report.ToString().TrimEnd() + "\n";
    }

    private static void WriteOverview(StringBuilder report, ReportData data)
    {
        report.AppendLine("## Summary");
        report.AppendLine();
        report.AppendLine($"- Date used: {data.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        report.AppendLine($"- People: {data.Tree.People.Count}, of whom {data.Tree.People.Count(person => person.IsPrivate)} are marked private");
        report.AppendLine($"- Families: {data.Tree.Families.Count}");
        report.AppendLine($"- Events: {data.Tree.EventCount}");
        report.AppendLine($"- Treated as living: {data.LivingPeople.Count()}");
        report.AppendLine($"- Treated as deceased: {data.Tree.People.Count - data.LivingPeople.Count()}");
        report.AppendLine();
        WriteList(report, "### Warnings", null, data.Warnings.Select(Escape));
    }

    private static void WriteBranches(StringBuilder report, ReportData data)
    {
        report.AppendLine("## Branches");
        report.AppendLine();
        report.AppendLine("People can be in several branches, so the totals overlap.");
        report.AppendLine();
        report.AppendLine("| Branch | Starting person | Tagged | Through parents only | Through a partner | Total |");
        report.AppendLine("|---|---|---:|---:|---:|---:|");
        foreach (var branch in data.Settings.Branches)
        {
            var count = CountMembers(data, branch);
            var startingPerson = data.Tree.People.First(person => person.GrampsId == branch.StartingPersonGrampsId);
            report.AppendLine($"| {Escape(branch.DisplayName)} | {NameOf(startingPerson)} | {count.Tagged} | {count.Inherited} | {count.ThroughPartner} | {count.Total} |");
        }

        report.AppendLine();
    }

    private static void WriteLivingPeople(StringBuilder report, ReportData data)
    {
        report.AppendLine("## People treated as living");
        report.AppendLine();
        report.AppendLine("Only their names and family links will be published, and the years of births, adoptions and marriages on family pages. If someone here has died, add a death record in Gramps.");
        report.AppendLine();
        foreach (var (reason, heading) in LivingHeadings)
        {
            var people = data.Tree.People.Where(person => data.LivingStatuses[person].Reason == reason);
            WriteList(report, $"### {heading}", null, people.Select(person => DescribeStatus(person, data)));
        }
    }

    private static void WriteUncertainDeaths(StringBuilder report, ReportData data)
    {
        report.AppendLine("## People treated as deceased on weaker evidence");
        report.AppendLine();
        report.AppendLine("Please check these. If one is wrong, a living person's details would be published.");
        report.AppendLine();
        WriteGroup("### Only a private record", status => status.ReliesOnPrivateRecord);
        WriteGroup("### Only a probate record", status => status.ReliesOnProbate);
        WriteGroup("### Only an estimated birth date", status => status.Reason == LivingStatusReason.EstimatedBornTooLongAgo);

        void WriteGroup(string heading, Func<LivingStatus, bool> belongs) => WriteList(
            report,
            heading,
            null,
            data.Tree.People.Where(person => belongs(data.LivingStatuses[person])).Select(person => DescribeStatus(person, data)));
    }

    private static void WriteWithheldItems(StringBuilder report, ReportData data)
    {
        report.AppendLine("## Left out of the website");
        report.AppendLine();
        WriteGroup("### Photos and scans", WithheldKind.PhotoOrScan);
        WriteGroup("### Notes and other text", WithheldKind.Text);
        WriteGroup(
            "### Births, marriages and family events shared with someone living or private",
            WithheldKind.SharedEvent,
            "These are left out of people's own pages, because their dates belong to that person too. The family's page shows births, adoptions and marriages of living people, with only the year. To hide one there too, mark the event as private in Gramps.");
        WriteGroup(
            "### Other shared events, shown without someone living or private",
            WithheldKind.UnnamedAtSharedEvent,
            "People who have died keep these events on their pages. The event's notes and scans are left out, and nobody hidden is named or counted. Please check the text still shown, because words such as \"Household of seven\" could hint at someone.");
        WriteGroup(
            "### Sources shown although their titles name someone living or private",
            WithheldKind.ShownSourceTitle,
            "Every source is listed, with a short warning below these ones. Their scans are left out, and their notes and other text are still checked. To leave one out, mark the source as private in Gramps.");
        WriteGroup(
            "### Citations shown although their titles name someone living or private",
            WithheldKind.ShownCitationTitle,
            "These have a short warning too, and their notes are still checked. To leave one out, mark the citation as private in Gramps.");

        void WriteGroup(string heading, WithheldKind kind, string? introduction = null) => WriteList(
            report,
            heading,
            introduction,
            data.Site.Withheld.Where(item => item.Kind == kind).Select(item => Escape($"{item.Item}: {item.Reason}")));
    }

    private static void WriteList(StringBuilder report, string heading, string? introduction, IEnumerable<string> items)
    {
        var lines = items.ToList();
        report.AppendLine($"{heading} ({lines.Count})");
        report.AppendLine();
        if (introduction is not null && lines.Count > 0)
        {
            report.AppendLine(introduction);
            report.AppendLine();
        }

        report.AppendLine(lines.Count == 0 ? "None" : string.Join(Environment.NewLine, lines.Select(line => $"- {line}")));
        report.AppendLine();
    }

    private static IEnumerable<string> RecordsToFix(ReportData data) => data.Tree.ParentLinks
        .Where(link => link.IsUnusual)
        .Select(link => $"Family {link.FamilyGrampsId}: {link.Child} has the relationship \"{link.Relationship}\" to {link.Parent}, so no branches pass between them.")
        .Concat(data.Tree.Problems);

    private static (int Tagged, int Inherited, int ThroughPartner, int Total) CountMembers(ReportData data, BranchSettings branch)
    {
        var memberships = data.Memberships.Values;
        var tagged = memberships.Count(membership => membership.TaggedBranches.Contains(branch));
        var inherited = memberships.Count(membership => membership.InheritedBranches.Contains(branch) && !membership.TaggedBranches.Contains(branch));
        var throughPartner = memberships.Count(membership => membership.PartnerBranches.Contains(branch));
        return (tagged, inherited, throughPartner, tagged + inherited + throughPartner);
    }

    private static string DescribeStatus(Person person, ReportData data) =>
        $"{NameOf(person)}: {Escape(data.LivingStatuses[person].Explanation)}";

    private static string DescribeGap(TaggingGap gap) => $"{NameOf(gap.Person)} {Escape(gap.Description)}";

    private static string NameOf(Person person) => Escape(person.ToString()) + (person.IsPrivate ? " (private)" : "");

    /// <summary>Stops characters in names from being read as Markdown or HTML.</summary>
    private static string Escape(string text)
    {
        var escaped = new StringBuilder(text.Length);
        foreach (var character in text.ReplaceLineEndings(" "))
        {
            if (@"\`*_[]<>|#".Contains(character))
            {
                escaped.Append('\\');
            }

            escaped.Append(character);
        }

        return escaped.ToString();
    }
}
