using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Tests;

/// <summary>Checks that a mistake in the privacy rules would stop the build. The sample sites show that correct pages pass.</summary>
public sealed class LivingDetailsCheckTests
{
    private static readonly PersonLink Amy = new("I1", "Amy Moss", null, null);

    private static readonly PersonLink Beth = new("I2", "Beth Moss", new LifeDates(SampleDates.Publish("1901"), SampleDates.Publish("1970")), null);

    private static readonly PublishedPerson Person = new()
    {
        Link = Amy,
        Surname = "Moss",
        HasPublicName = true,
        IsTreatedAsLiving = true,
        Gender = Gender.Female,
        Parents = [],
        ParentFamilies = [],
        Couples = [],
        Siblings = [],
        HalfSiblings = [],
    };

    private static readonly PublishedFamily Family = new()
    {
        GrampsId = "F1",
        Page = new PageLink("families/F1.html", "A family"),
        Line = null,
        Partners = [Amy],
        Children = [],
        HasLivingPartner = true,
        Events = [YearOnly("after 14 March 1990")],
    };

    public static TheoryData<PublishedPerson> PeopleWithDetails =>
    [
        Person with { Link = Amy with { Dates = new LifeDates(SampleDates.Publish("1990"), null) } },
        Person with { IsTreatedAsLiving = false },
        Person with { Summary = "Carpenter." },
        Person with { OtherNames = ["Annie"] },
        Person with { Events = [Event("1990")] },
        Person with { Parents = [Beth with { Relationship = Relationship.OfParent(RelationshipKind.Adoption) }] },
        Person with { Notes = [new PublishedNote("A note", [])] },
        Person with { Portrait = new PublishedPortrait("a.jpg", "a.jpg", 1, 1, IsCropped: false) },
    ];

    public static TheoryData<PublishedFamily> FamiliesWithDetails =>
    [
        Family with { Notes = [new PublishedNote("A note", [])] },
        Family with { Children = [Amy with { Relationship = Relationship.OfChild(RelationshipKind.Adoption) }] },
        Family with { Children = [Amy with { Relationship = Relationship.OfChildToEach([(Relationship.OfChild(RelationshipKind.Adoption), "Beth")]) }] },
        Family with { Marriage = new PublishedMarriage(new SingleYear(1990, IsAbout: false), "Wattle Creek") },
        Family with { Events = [Event("14 March 1990")] },
        Family with { Events = [Event("1990") with { Date = new PublishedDate("14 March 1990", SampleDates.Publish("1990").Parts) }] },
        Family with { Events = [Event("1990") with { Date = new PublishedDate("1990", SampleDates.Publish("14 March 1990").Parts) }] },
        Family with { Events = [Event("1990") with { Description = "At home" }] },
        Family with { Events = [Event("1990") with { Place = new PageLink("places/P1.html", "Wattle Creek") }] },
        Family with { HasLivingPartner = false, Partners = [], Events = [Event("14 March 1990") with { Child = Amy }] },
    ];

    [Fact]
    public void Names_families_and_years_are_allowed() => Check([Person], [Family]);

    [Theory]
    [MemberData(nameof(PeopleWithDetails))]
    public void Any_detail_on_the_page_of_someone_living_stops_the_build(PublishedPerson person) =>
        Assert.Contains("I1", Assert.Throws<UserFacingException>(() => Check([person], [])).Message);

    [Theory]
    [MemberData(nameof(FamiliesWithDetails))]
    public void More_than_a_year_about_someone_living_on_a_family_page_stops_the_build(PublishedFamily family) =>
        Assert.Contains("F1", Assert.Throws<UserFacingException>(() => Check([], [family])).Message);

    [Fact]
    public void A_living_child_s_adoption_on_a_parent_s_page_stops_the_build()
    {
        var child = Amy with { Relationship = Relationship.OfChild(RelationshipKind.Adoption) };
        var parent = Person with { Link = Beth, IsTreatedAsLiving = false, Couples = [new PublishedCouple(null, [child], null)] };

        Assert.Contains("I2", Assert.Throws<UserFacingException>(() => Check([parent], [])).Message);
    }

    private static void Check(PublishedPerson[] people, PublishedFamily[] families) =>
        LivingDetailsCheck.ThrowIfAnyAreShown(people, families, new HashSet<string> { "I1" });

    private static PublishedEvent YearOnly(string date) => Event("1990") with { Date = PublishedDate.OfYearOnly(SampleDates.ReadFromGramps(date)) };

    private static PublishedEvent Event(string date) => new(EventKind.Marriage, "Marriage", null, SampleDates.Publish(date), null, null, []) { Year = 1990 };
}
