using Forebears.Generator.Model;
using Forebears.Generator.Rules;

namespace Forebears.Generator.Tests;

public class BranchAssignerTests
{
    private readonly TreeBuilder tree = new();

    [Fact]
    public void Child_belongs_to_both_parents_branches_but_keeps_their_own_main_line()
    {
        var paternalGrandfather = tree.AddPerson("paternalGrandfather", 1);
        var paternalGrandmother = tree.AddPerson("paternalGrandmother", 2);
        var maternalGrandfather = tree.AddPerson("maternalGrandfather", 3);
        var maternalGrandmother = tree.AddPerson("maternalGrandmother", 4);
        // The child is added before the parents to show that order in the file does not matter.
        var child = tree.AddPerson("child", 1);
        var father = tree.AddPerson("father", 1);
        var mother = tree.AddPerson("mother", 3);
        tree.AddFamily(father, mother, child);
        tree.AddFamily(paternalGrandfather, paternalGrandmother, father);
        tree.AddFamily(maternalGrandfather, maternalGrandmother, mother);

        AssertBranches(father, 1, 2);
        AssertBranches(mother, 3, 4);
        AssertBranches(child, 1, 2, 3, 4);
        AssertBranches(paternalGrandfather, 1);
        Assert.Equal("Line 1", Assign()[child].MainLine?.DisplayName);
    }

    [Fact]
    public void Child_of_cousins_belongs_to_each_shared_branch_once()
    {
        var grandparent = tree.AddPerson("grandparent", 1);
        var brother = tree.AddPerson("brother", 1);
        var sister = tree.AddPerson("sister", 1);
        var firstCousin = tree.AddPerson("firstCousin", 1);
        var secondCousin = tree.AddPerson("secondCousin", 2);
        var child = tree.AddPerson("child");
        tree.AddFamily(grandparent, null, brother, sister);
        tree.AddFamily(brother, null, firstCousin);
        tree.AddFamily(null, sister, secondCousin);
        tree.AddFamily(secondCousin, firstCousin, child);

        AssertBranches(child, 1, 2);
    }

    [Theory]
    [InlineData("Birth", true)]
    [InlineData("Adopted", true)]
    [InlineData("Unknown", true)]
    [InlineData("Stepchild", false)]
    [InlineData("Foster", false)]
    [InlineData("None", false)]
    [InlineData("Sponsored", false)]
    [InlineData("Other", false)]
    [InlineData("A custom relationship", false)]
    public void Only_birth_adopted_and_unknown_relationships_pass_branches(string relationship, bool passes)
    {
        var father = tree.AddPerson("father", 1);
        var child = tree.AddPerson("child");
        tree.AddFamilyWithRelationships(father, null, relationship, "Birth", child);

        AssertBranches(child, passes ? [1] : []);
    }

    [Fact]
    public void Each_parents_relationship_is_considered_separately()
    {
        var stepfather = tree.AddPerson("stepfather", 1);
        var mother = tree.AddPerson("mother", 2);
        var child = tree.AddPerson("child");
        tree.AddFamilyWithRelationships(stepfather, mother, "Stepchild", "Adopted", child);

        AssertBranches(child, 2);
    }

    [Fact]
    public void Untagged_spouse_joins_all_partners_branches_without_passing_them_on()
    {
        var spouse = tree.AddPerson("spouse");
        var firstPartner = tree.AddPerson("firstPartner", 1);
        var secondPartner = tree.AddPerson("secondPartner", 2);
        var unrelatedPartner = tree.AddPerson("unrelatedPartner");
        var childWithFirstPartner = tree.AddPerson("childWithFirstPartner");
        var childWithUnrelatedPartner = tree.AddPerson("childWithUnrelatedPartner");
        var parentOfSpouse = tree.AddPerson("parentOfSpouse");
        tree.AddFamily(null, parentOfSpouse, spouse);
        tree.AddFamily(firstPartner, spouse, childWithFirstPartner);
        tree.AddFamily(secondPartner, spouse);
        tree.AddFamily(unrelatedPartner, spouse, childWithUnrelatedPartner);

        AssertBranches(spouse, 1, 2);
        AssertBranches(childWithFirstPartner, 1);
        AssertBranches(childWithUnrelatedPartner);
        AssertBranches(unrelatedPartner);
        AssertBranches(parentOfSpouse);
        Assert.Null(Assign()[spouse].MainLine);
    }

    [Fact]
    public void Spouse_with_any_branch_does_not_gain_their_partners()
    {
        var husband = tree.AddPerson("husband", 1);
        var taggedWife = tree.AddPerson("taggedWife", 2);
        var father = tree.AddPerson("father", 3);
        var untaggedWife = tree.AddPerson("untaggedWife");
        tree.AddFamily(father, null, untaggedWife);
        tree.AddFamily(husband, taggedWife);
        tree.AddFamily(husband, untaggedWife);

        AssertBranches(taggedWife, 2);
        AssertBranches(untaggedWife, 3);
        AssertBranches(husband, 1);
    }

    [Fact]
    public void Two_tags_give_both_branches_but_no_main_line()
    {
        var person = tree.AddPersonWithTags("person", ["TAG 1", "TAG 2"]);

        AssertBranches(person, 1, 2);
        Assert.Null(Assign()[person].MainLine);
    }

    [Fact]
    public void Being_your_own_ancestor_stops_with_the_people_involved()
    {
        var older = tree.AddPerson("older");
        var younger = tree.AddPerson("younger");
        var descendant = tree.AddPerson("descendant");
        tree.AddFamily(older, null, younger);
        tree.AddFamily(younger, null, older, descendant);

        var exception = Assert.Throws<UserFacingException>(Assign);
        Assert.Contains("older (older)", exception.Message);
        Assert.Contains("younger (younger)", exception.Message);
        Assert.DoesNotContain("descendant", exception.Message);
    }

    private IReadOnlyDictionary<Person, BranchMembership> Assign() => BranchAssigner.Assign(tree.Build(), TreeBuilder.Settings);

    private void AssertBranches(Person person, params int[] lineNumbers) => Assert.Equal(
        lineNumbers.Select(number => $"Line {number}"),
        Assign()[person].AllBranches.Select(branch => branch.DisplayName).Order());
}
