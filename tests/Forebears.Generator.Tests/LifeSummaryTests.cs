using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Tests;

/// <summary>Checks the sentences that introduce someone. They may only repeat what the records say.</summary>
public sealed class LifeSummaryTests
{
    private static readonly PersonLink Amy = Link("I2", "Amy Moss");

    [Fact]
    public void A_full_life_is_told_in_order()
    {
        var person = Someone([Birth("1901"), Work("Carpenter"), Marriage(Amy, "9 April 1927"), Death("1970", 69)], siblingCount: 4);

        Assert.Equal("Carpenter. Born in Wattle Creek, one of 5 children. Married Amy Moss in 1927 and died aged 69.", LifeSummary.Describe(person, Gender.Female, "Wattle Creek", null));
    }

    [Fact]
    public void Someone_who_moved_country_came_to_the_new_one()
    {
        var person = Someone([Birth("1870"), Marriage(Amy, "About 1895"), Death("1948", 77)]);

        Assert.Equal(
            "Born in Little Marlow, England. Came to Australia in 1881, married Amy Moss in about 1895, and died aged 77.",
            LifeSummary.Describe(person, Gender.Female, "Little Marlow, England", ("Australia", Event("Immigration", "3 May 1881"))));
    }

    [Theory]
    [InlineData("At Sea", "Born at sea.")]
    [InlineData("Atherton, England", "Born in Atherton, England.")]
    public void A_birth_at_sea_reads_naturally(string birthplace, string expected) =>
        Assert.Equal(expected, LifeSummary.Describe(Someone([]), Gender.Female, birthplace, null));

    [Fact]
    public void Nothing_is_said_when_nothing_is_known() => Assert.Null(LifeSummary.Describe(Someone([]), Gender.Female, null, null));

    [Theory]
    [InlineData("Widow")]
    [InlineData("married")]
    [InlineData("No Work")]
    [InlineData("Baker (maybe)")]
    [InlineData("Beekeeper (?)")]
    [InlineData("Worked in the office of a very large company that made many things")]
    public void Entries_that_are_not_a_clear_occupation_are_left_out(string description) =>
        Assert.Null(LifeSummary.Describe(Someone([Work(description)]), Gender.Female, null, null));

    [Fact]
    public void The_occupation_recorded_most_often_is_used() =>
        Assert.Equal("Farmer.", LifeSummary.Describe(Someone([Work("Clerk"), Work("Farmer"), Work("farmer")]), Gender.Female, null, null));

    [Theory]
    [InlineData("About 1901", "1970", "Died aged about 69.")]
    [InlineData("1901", "Before 1970", "Died aged about 69.")]
    [InlineData("2 March 1901", "1 May 1970", "Died aged 69.")]
    public void An_age_from_an_uncertain_date_is_uncertain(string birth, string death, string expected) =>
        Assert.Equal(expected, LifeSummary.Describe(Someone([Birth(birth), Death(death, 69)]), Gender.Female, null, null));

    [Fact]
    public void Two_marriages_are_named_and_more_are_counted()
    {
        var (beth, cath) = (Link("I3", "Beth Lane"), Link("I4", "Cath Frost"));

        Assert.Equal("Married Amy Moss in 1890, then Beth Lane.", LifeSummary.Describe(Someone([Marriage(Amy, "1890"), Marriage(beth, null)]), Gender.Female, null, null));
        Assert.Equal(
            "Married Amy Moss in 1890, then Beth Lane in 1901, and died aged 59.",
            LifeSummary.Describe(Someone([Birth("1850"), Marriage(Amy, "1890"), Marriage(beth, "1901"), Death("1909", 59)]), Gender.Female, null, null));
        Assert.Equal("Married 3 times.", LifeSummary.Describe(Someone([Marriage(Amy, "1890"), Marriage(beth, null), Marriage(cath, "1900")]), Gender.Female, null, null));
    }

    [Theory]
    [InlineData(Gender.Male, "Born in Wattle Creek, son of Will Ashford and Edith Moss.")]
    [InlineData(Gender.Female, "Born in Wattle Creek, daughter of Will Ashford and Edith Moss.")]
    [InlineData(Gender.Unknown, "Born in Wattle Creek, child of Will Ashford and Edith Moss.")]
    public void Parents_are_named_if_the_family_was_small(Gender gender, string expected) =>
        Assert.Equal(expected, LifeSummary.Describe(Someone([]) with { Parents = [Link("I8", "Will Ashford"), Link("I9", "Edith Moss")] }, gender, "Wattle Creek", null));

    [Fact]
    public void Parents_are_not_named_if_one_is_a_step_parent_or_has_no_name()
    {
        Assert.Null(LifeSummary.Describe(Someone([]) with { Parents = [Link("I8", "Will Ashford") with { Relationship = "stepparent" }] }, Gender.Male, null, null));
        Assert.Null(LifeSummary.Describe(Someone([]) with { Parents = [Link("I8", PublishedSite.NameWithheld)] }, Gender.Male, null, null));
    }

    [Fact]
    public void Children_are_counted_without_stepchildren()
    {
        var (dora, evan, finn) = (Link("I5", "Dora"), Link("I6", "Evan"), Link("I7", "Finn") with { Relationship = "stepchild" });

        Assert.Equal("Had 2 children.", LifeSummary.Describe(Someone([]) with { Couples = [new PublishedCouple(Amy, [dora, evan, finn], null)] }, Gender.Male, null, null));
        Assert.Equal("Married Amy Moss in 1890, had a child, and died aged 59.", LifeSummary.Describe(
            Someone([Birth("1850"), Marriage(Amy, "1890"), Death("1909", 59)]) with { Couples = [new PublishedCouple(Amy, [dora], null)] }, Gender.Male, null, null));
    }

    [Fact]
    public void Children_are_not_credited_to_a_spouse_who_was_not_their_parent()
    {
        var (dora, evan) = (Link("I5", "Dora"), Link("I6", "Evan"));
        var person = Someone([Marriage(Amy, "1890"), Death("1909", 59)]) with
        {
            Couples = [new PublishedCouple(Link("I3", "Beth Lane"), [dora], null), new PublishedCouple(Amy, [evan], null)],
        };

        Assert.Equal("Had 2 children. Married Amy Moss in 1890 and died aged about 59.", LifeSummary.Describe(person, Gender.Male, null, null));
    }

    private static PublishedPerson Someone(IReadOnlyList<PublishedEvent> events, int siblingCount = 0) => new()
    {
        Link = Link("I1", "Dan Ashford"),
        Parents = siblingCount > 0 ? [Link("I9", "Edith Ashford")] : [],
        ParentFamilies = [],
        Couples = [],
        Siblings = Enumerable.Range(20, siblingCount).Select(number => Link($"I{number}", "A sibling")).ToList(),
        HalfSiblings = [],
        Events = events,
    };

    private static PersonLink Link(string id, string name) => new(id, name, null, null);

    private static PublishedEvent Event(string title, string? date, PersonLink? partner = null, string? description = null) => new(title, partner, date, null, description, []);

    private static PublishedEvent Birth(string date) => Event("Birth", date) with { IsBirth = true };

    private static PublishedEvent Death(string date, int age) => Event("Death", date) with { IsDeath = true, Age = age };

    private static PublishedEvent Marriage(PersonLink partner, string? date) => Event("Marriage", date, partner);

    private static PublishedEvent Work(string description) => Event("Occupation", null, description: description);
}
