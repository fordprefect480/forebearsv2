using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Rules;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Reporting;

/// <summary>Everything the report shows, worked out from the export and settings.</summary>
public sealed record ReportData(
    FamilyTree Tree,
    SiteSettings Settings,
    DateOnly Today,
    IReadOnlyDictionary<Person, BranchMembership> Memberships,
    IReadOnlyDictionary<Person, LivingStatus> LivingStatuses,
    TaggingGaps TaggingGaps,
    PublishedSite Site,
    IReadOnlyList<string> Warnings)
{
    public static ReportData Create(FamilyTree tree, SiteSettings settings, DateOnly today, MediaFolder? mediaFolder = null)
    {
        SettingsReader.CheckPeopleExist(settings, tree);
        var memberships = BranchAssigner.Assign(tree, settings);
        var livingStatuses = LivingStatusEvaluator.Evaluate(tree, settings.AssumeLivingIfBornWithinYears, today);
        return new ReportData(
            tree,
            settings,
            today,
            memberships,
            livingStatuses,
            TaggingGapFinder.Find(tree, settings, memberships),
            PublishedSiteBuilder.Build(tree, settings, memberships, livingStatuses, mediaFolder),
            FindWarnings(tree, settings));
    }

    public IEnumerable<Person> PeopleWithoutBranch => Tree.People.Where(person => Memberships[person].AllBranches.Count == 0);

    public IEnumerable<Person> LivingPeople => Tree.People.Where(person => LivingStatuses[person].IsLiving);

    private static List<string> FindWarnings(FamilyTree tree, SiteSettings settings)
    {
        var warnings = settings.Branches
            .SelectMany(branch => branch.GrampsTags
                .Where(tag => !tree.TagNames.Contains(tag))
                .Select(tag => $"The tag \"{tag}\" for {branch.DisplayName} is not in the export. Check its spelling in the settings file."))
            .ToList();

        var openingIds = settings.Branches.Select(branch => branch.StartingPersonGrampsId).Append(settings.DefaultPersonGrampsId).ToHashSet();
        warnings.AddRange(tree.People
            .Where(person => person.IsPrivate && openingIds.Contains(person.GrampsId))
            .Select(person => $"{person} is a starting or default person but is marked private, so the tree could not open on them."));
        return warnings;
    }
}
