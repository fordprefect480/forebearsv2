using Forebears.Generator.Model;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Rules;

/// <summary>The branches one person belongs to, and how they came to belong to them.</summary>
/// <param name="TaggedBranches">From the person's own tags. Normally none or one.</param>
/// <param name="InheritedBranches">From their parents, whether or not they are also tagged for them.</param>
/// <param name="PartnerBranches">From their partners. Only filled in for people with no other branch.</param>
public sealed record BranchMembership(
    IReadOnlySet<BranchSettings> TaggedBranches,
    IReadOnlySet<BranchSettings> InheritedBranches,
    IReadOnlySet<BranchSettings> PartnerBranches)
{
    /// <summary>The line used for the person's colour and label, or null if they have no tag or conflicting tags.</summary>
    public BranchSettings? MainLine => TaggedBranches.Count == 1 ? TaggedBranches.Single() : null;

    public IReadOnlySet<BranchSettings> AllBranches { get; } =
        TaggedBranches.Concat(InheritedBranches).Concat(PartnerBranches).ToHashSet();
}

/// <summary>Works out which branches everyone belongs to, following the branch rules in BRIEF.md.</summary>
public static class BranchAssigner
{
    public static IReadOnlyDictionary<Person, BranchMembership> Assign(FamilyTree tree, SiteSettings settings)
    {
        var linksToParents = tree.ParentLinks.Where(link => link.PassesBranches).ToLookup(link => link.Child);
        var memberships = new Dictionary<Person, BranchMembership>();

        foreach (var person in OrderOldestGenerationFirst(tree.People, linksToParents))
        {
            var tagged = settings.Branches.Where(branch => branch.GrampsTags.Any(person.TagNames.Contains)).ToHashSet();
            var inherited = linksToParents[person].SelectMany(link => memberships[link.Parent].AllBranches).ToHashSet();
            memberships[person] = new BranchMembership(tagged, inherited, new HashSet<BranchSettings>());
        }

        AddPartnerBranches(tree, memberships);
        return memberships;
    }

    /// <summary>
    /// Gives people with no branch those of their partners. Every result is worked out before any is
    /// stored, so branches never travel on from one partner to another, or to a partner's other children.
    /// </summary>
    private static void AddPartnerBranches(FamilyTree tree, Dictionary<Person, BranchMembership> memberships)
    {
        var additions = tree.Families
            .SelectMany(family => family.Partners.SelectMany(person => family.Partners
                .Where(partner => partner != person)
                .Select(partner => (Person: person, Partner: partner))))
            .Where(couple => memberships[couple.Person].AllBranches.Count == 0)
            .GroupBy(couple => couple.Person, couple => memberships[couple.Partner].AllBranches)
            .Select(group => (Person: group.Key, Branches: group.SelectMany(branches => branches).ToHashSet()))
            .ToList();

        foreach (var (person, branches) in additions)
        {
            memberships[person] = new BranchMembership(new HashSet<BranchSettings>(), new HashSet<BranchSettings>(), branches);
        }
    }

    private static List<Person> OrderOldestGenerationFirst(IReadOnlyList<Person> people, ILookup<Person, ParentLink> linksToParents)
    {
        var linksToChildren = people.SelectMany(person => linksToParents[person]).ToLookup(link => link.Parent);
        var parentsStillToPlace = people.ToDictionary(person => person, person => linksToParents[person].Count());
        var ready = new Queue<Person>(people.Where(person => parentsStillToPlace[person] == 0));
        var ordered = new List<Person>(people.Count);

        while (ready.TryDequeue(out var person))
        {
            ordered.Add(person);
            foreach (var link in linksToChildren[person])
            {
                if (--parentsStillToPlace[link.Child] == 0)
                {
                    ready.Enqueue(link.Child);
                }
            }
        }

        if (ordered.Count < people.Count)
        {
            throw new UserFacingException(DescribeLoop(people.Except(ordered).ToHashSet(), linksToParents));
        }

        return ordered;
    }

    /// <summary>Everyone who could not be placed has a parent who could not be placed, so following them finds the loop.</summary>
    private static string DescribeLoop(HashSet<Person> unplaced, ILookup<Person, ParentLink> linksToParents)
    {
        var path = new List<Person>();
        var current = unplaced.First();
        while (!path.Contains(current))
        {
            path.Add(current);
            current = linksToParents[current].Select(link => link.Parent).First(unplaced.Contains);
        }

        var loop = path.Skip(path.IndexOf(current)).Append(current);
        return "Someone is recorded as their own ancestor. Please correct this in Gramps and export again.\n"
            + "Each person here is a child of the next: " + string.Join(" → ", loop);
    }
}
