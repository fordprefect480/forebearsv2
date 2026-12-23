using Forebears.Generator.Model;
using Forebears.Generator.Rules;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Reporting;

public sealed record TaggingGap(Person Person, string Description);

public sealed record TaggingGaps(IReadOnlyList<TaggingGap> Likely, IReadOnlyList<TaggingGap> WorthChecking);

/// <summary>Finds people whose tags look missing or wrong, given that children normally take their father's line.</summary>
public static class TaggingGapFinder
{
    public static TaggingGaps Find(FamilyTree tree, SiteSettings settings, IReadOnlyDictionary<Person, BranchMembership> memberships)
    {
        var likely = new List<TaggingGap>();
        var worthChecking = new List<TaggingGap>();
        var linksToParents = tree.ParentLinks.Where(link => link.PassesBranches).ToLookup(link => link.Child);

        foreach (var person in tree.People)
        {
            var ownLines = memberships[person].TaggedBranches;
            var fathers = linksToParents[person].Where(link => link.Role == ParentRole.Father).Select(link => link.Parent).Distinct().ToList();
            var taggedFathers = fathers.Where(IsTagged).ToList();
            var taggedMothers = linksToParents[person]
                .Where(link => link.Role == ParentRole.Mother && IsTagged(link.Parent))
                .Select(link => link.Parent)
                .Distinct()
                .ToList();

            if (ownLines.Count > 1)
            {
                likely.Add(new TaggingGap(person, $"is tagged for more than one line: {Names(ownLines)}"));
            }

            if (ownLines.Count == 0 && taggedFathers.Count > 0)
            {
                likely.Add(new TaggingGap(person, $"has no tag, but their father {taggedFathers[0]} is tagged {Lines(taggedFathers[0])}"));
            }
            else if (ownLines.Count == 0 && taggedMothers.Count > 0)
            {
                worthChecking.Add(new TaggingGap(person, $"has no tag. Only their mother {taggedMothers[0]} is tagged, {Lines(taggedMothers[0])}"));
            }
            else if (ownLines.Count > 0 && taggedFathers.Count > 0 && !taggedFathers.Any(father => memberships[father].TaggedBranches.Overlaps(ownLines)))
            {
                likely.Add(new TaggingGap(person, $"is tagged {Names(ownLines)}, but their father {taggedFathers[0]} is tagged {Lines(taggedFathers[0])}"));
            }

            if (ownLines.Count > 0)
            {
                worthChecking.AddRange(fathers
                    .Where(father => !IsTagged(father))
                    .Select(father => new TaggingGap(father, $"has no tag, but their child {person} is tagged {Names(ownLines)}")));
            }
        }

        foreach (var branch in settings.Branches)
        {
            var startingPerson = tree.People.First(person => person.GrampsId == branch.StartingPersonGrampsId);
            if (!memberships[startingPerson].TaggedBranches.Contains(branch))
            {
                worthChecking.Add(new TaggingGap(startingPerson, $"is the starting person for {branch.DisplayName}, but is not tagged for it"));
            }
        }

        return new TaggingGaps(likely, worthChecking);

        bool IsTagged(Person person) => memberships[person].TaggedBranches.Count > 0;

        string Lines(Person person) => Names(memberships[person].TaggedBranches);

        static string Names(IEnumerable<BranchSettings> branches) => string.Join(" and ", branches.Select(branch => branch.DisplayName));
    }
}
