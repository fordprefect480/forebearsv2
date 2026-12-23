using Forebears.Generator.Model;
using Forebears.Generator.Rules;

namespace Forebears.Generator.Tests;

public class LivingStatusEvaluatorTests
{
    // With a 110-year limit, people born before 15 June 1916 are treated as deceased.
    private static readonly DateOnly Today = new(2026, 6, 15);

    private readonly TreeBuilder tree = new();

    [Theory]
    [InlineData("Death")]
    [InlineData("Burial")]
    [InlineData("Cremation")]
    public void Undated_death_record_is_enough(string eventType)
    {
        var status = Evaluate(tree.AddPerson("person", events: [Event(eventType), Birth(1990)]));

        Assert.Equal(LivingStatusReason.DeathRecord, status.Reason);
        Assert.False(status.ReliesOnPrivateRecord);
        Assert.False(status.ReliesOnProbate);
    }

    [Fact]
    public void Probate_alone_counts_but_is_flagged()
    {
        var status = Evaluate(tree.AddPerson("person", events: [Event("Probate")]));

        Assert.False(status.IsLiving);
        Assert.True(status.ReliesOnProbate);
    }

    [Fact]
    public void Private_death_counts_but_is_flagged()
    {
        var status = Evaluate(tree.AddPerson("person", events: [Event("Death", isPrivate: true)]));

        Assert.False(status.IsLiving);
        Assert.True(status.ReliesOnPrivateRecord);
    }

    [Fact]
    public void Private_death_is_not_flagged_when_an_old_birth_already_proves_it()
    {
        var status = Evaluate(tree.AddPerson("person", events: [Event("Death", isPrivate: true), Birth(1850)]));

        Assert.False(status.IsLiving);
        Assert.False(status.ReliesOnPrivateRecord);
    }

    [Fact]
    public void Private_old_birth_counts_but_is_flagged()
    {
        var status = Evaluate(tree.AddPerson("person", events: [Birth(1850) with { IsPrivate = true }]));

        Assert.False(status.IsLiving);
        Assert.True(status.ReliesOnPrivateRecord);
    }

    [Fact]
    public void Birth_exactly_at_the_limit_is_living_and_a_day_earlier_is_not()
    {
        var atLimit = tree.AddPerson("atLimit", events: [Event("Birth", new DateOnly(1916, 6, 15))]);
        var dayEarlier = tree.AddPerson("dayEarlier", events: [Event("Birth", new DateOnly(1916, 6, 14))]);

        Assert.True(Evaluate(atLimit).IsLiving);
        Assert.False(Evaluate(dayEarlier).IsLiving);
    }

    [Fact]
    public void Latest_of_several_births_is_used()
    {
        var person = tree.AddPerson("person", events: [Birth(1850), Birth(1950)]);

        Assert.True(Evaluate(person).IsLiving);
    }

    [Fact]
    public void Nobody_is_deceased_without_evidence()
    {
        Assert.Equal(LivingStatusReason.NotEnoughEvidence, Evaluate(tree.AddPerson("person")).Reason);
    }

    [Fact]
    public void Marriage_shows_that_both_partners_were_already_born()
    {
        var husband = tree.AddPerson("husband");
        var wife = tree.AddPerson("wife");
        tree.AddFamilyWithEvents(husband, wife, [Event("Marriage", new DateOnly(1890, 1, 1))]);

        Assert.Equal(LivingStatusReason.EstimatedBornTooLongAgo, Evaluate(husband).Reason);
        Assert.Equal(LivingStatusReason.EstimatedBornTooLongAgo, Evaluate(wife).Reason);
    }

    [Theory]
    [InlineData(1927, false)] // Born by the end of 1915.
    [InlineData(1928, true)] // Born by the end of 1916.
    public void Parent_is_at_least_twelve_years_older_than_their_child(int childBirthYear, bool isLiving)
    {
        var parent = tree.AddPerson("parent");
        tree.AddFamily(parent, null, tree.AddPerson("child", events: [Birth(childBirthYear)]));

        Assert.Equal(isLiving, Evaluate(parent).IsLiving);
    }

    [Theory]
    [InlineData(Gender.Female, 1855, false)]
    [InlineData(Gender.Female, 1856, true)]
    [InlineData(Gender.Male, 1825, false)]
    [InlineData(Gender.Male, 1826, true)]
    [InlineData(Gender.Unknown, 1826, true)]
    public void Child_is_born_before_their_parent_reaches_the_oldest_age(Gender parentGender, int parentBirthYear, bool isLiving)
    {
        var child = tree.AddPerson("child");
        tree.AddFamily(tree.AddPerson("parent", gender: parentGender, events: [Birth(parentBirthYear)]), null, child);

        Assert.Equal(isLiving, Evaluate(child).IsLiving);
    }

    [Fact]
    public void Estimates_pass_through_several_generations()
    {
        var grandparent = tree.AddPerson("grandparent");
        var parent = tree.AddPerson("parent");
        tree.AddFamily(grandparent, null, parent);
        tree.AddFamily(parent, null, tree.AddPerson("child", events: [Birth(1935)]));

        Assert.True(Evaluate(parent).IsLiving);
        Assert.False(Evaluate(grandparent).IsLiving);
    }

    [Theory]
    [InlineData("Adopted")]
    [InlineData("Stepchild")]
    [InlineData("Unknown")]
    public void Estimates_use_only_birth_relatives(string relationship)
    {
        var parent = tree.AddPerson("parent");
        tree.AddFamilyWithRelationships(parent, null, relationship, "Birth", tree.AddPerson("child", events: [Birth(1850)]));

        Assert.Equal(LivingStatusReason.NotEnoughEvidence, Evaluate(parent).Reason);
    }

    [Fact]
    public void Recorded_birth_is_never_replaced_by_an_estimate()
    {
        var parent = tree.AddPerson("parent", events: [Birth(1950)]);
        tree.AddFamily(parent, null, tree.AddPerson("childWithWrongDate", events: [Birth(1850)]));

        Assert.Equal(LivingStatusReason.BornRecently, Evaluate(parent).Reason);
    }

    [Fact]
    public void Birth_after_a_date_that_conflicts_with_the_estimate_means_living()
    {
        var bornAfter1950 = new LifeEvent("E", "Birth", new EventDate("after 1950", new DateOnly(1950, 1, 1), null), false);
        var parent = tree.AddPerson("parent", events: [bornAfter1950]);
        tree.AddFamily(parent, null, tree.AddPerson("childWithWrongDate", events: [Birth(1850)]));

        Assert.Equal(LivingStatusReason.ConflictingEvidence, Evaluate(parent).Reason);
        Assert.True(Evaluate(parent).IsLiving);
    }

    private LivingStatus Evaluate(Person person) => LivingStatusEvaluator.Evaluate(tree.Build(), 110, Today)[person];

    private static LifeEvent Birth(int year) =>
        new("E", "Birth", new EventDate(year.ToString(), new DateOnly(year, 1, 1), new DateOnly(year, 12, 31)), false);

    private static LifeEvent Event(string type, DateOnly? date = null, bool isPrivate = false) =>
        new("E", type, date is null ? null : new EventDate($"{date:yyyy-MM-dd}", date, date), isPrivate);
}
