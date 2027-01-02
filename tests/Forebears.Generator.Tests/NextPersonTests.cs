using Forebears.Generator.Model;
using Forebears.Generator.Publishing;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Checks who each person's page leads on to, and how it describes them.</summary>
public sealed class NextPersonTests
{
    private static readonly PersonLink Dan = Link("I1", "Dan Ashford");
    private static readonly PersonLink Amy = Link("I2", "Amy Moss");
    private static readonly PersonLink Evan = Link("I3", "Evan Ashford");

    [Theory]
    [InlineData("9 April 1927", "who married Dan in 1927")]
    [InlineData("About 1927", "who married Dan in about 1927")]
    [InlineData("Between 1920 and 1927", "who married Dan")]
    [InlineData(null, "who married Dan")]
    public void A_marriage_has_only_a_clear_year(string? date, string expected)
    {
        var dan = Someone(Dan) with { Couples = [new PublishedCouple(Amy, [], null)], Events = [new PublishedEvent(EventKind.Marriage, "Marriage", Amy, date is null ? null : SampleDates.Publish(date), null, null, [])] };

        Assert.Equal(new NextPerson(Amy, expected), Choose(dan, Someone(Amy))[0].Next);
    }

    [Theory]
    [InlineData(Gender.Female, null, "Dan’s mother")]
    [InlineData(Gender.Male, null, "Dan’s father")]
    [InlineData(Gender.Unknown, null, "Dan’s parent")]
    [InlineData(Gender.Female, RelationshipKind.Adoption, "Dan’s adoptive mother")]
    public void Relatives_are_described_as_they_are_recorded(Gender gender, RelationshipKind? kind, string expected)
    {
        var dan = Someone(Dan) with { Parents = [Amy with { Relationship = kind is { } known ? Relationship.OfParent(known) : null }] };

        Assert.Equal(expected, Choose(dan, Someone(Amy, gender))[0].Next?.Connection);
    }

    [Fact]
    public void Someone_with_only_a_name_or_a_different_kind_of_relationship_is_never_next()
    {
        Assert.Null(Choose(Someone(Dan) with { Parents = [Amy] }, Someone(Amy) with { Summary = null })[0].Next);
        Assert.Null(Choose(Someone(Dan) with { Parents = [Amy with { Relationship = Relationship.OfParent(RelationshipKind.Step) }] }, Someone(Amy))[0].Next);
    }

    [Fact]
    public void A_living_relative_is_never_next()
    {
        var dan = Someone(Dan) with { Parents = [Amy], Couples = [new PublishedCouple(null, [Evan], null)] };
        var amy = Someone(Amy) with { IsTreatedAsLiving = true };

        var people = Choose(dan, amy, Someone(Evan, Gender.Male));

        Assert.Equal(new NextPerson(Evan, "Dan’s son"), people[0].Next);
    }

    [Fact]
    public void Following_the_links_goes_around_a_family_before_it_repeats()
    {
        var dan = Someone(Dan) with { Couples = [new PublishedCouple(Amy, [Evan], null)] };
        var amy = Someone(Amy) with { Couples = [new PublishedCouple(Dan, [Evan], null)] };
        var evan = Someone(Evan) with { Parents = [Dan, Amy] };

        var people = Choose(dan, amy, evan).ToDictionary(person => person.Link.GrampsId);

        var second = people["I1"].Next!.Person.GrampsId;
        var third = people[second].Next!.Person.GrampsId;
        Assert.Equal(3, new[] { "I1", second, third }.Distinct().Count());
    }

    [Fact]
    public void Someone_who_could_only_lead_straight_back_is_next_only_if_there_is_nobody_else()
    {
        var dan = Someone(Dan) with { Couples = [new PublishedCouple(Amy, [], null)], Siblings = [Evan] };
        var amy = Someone(Amy) with { Couples = [new PublishedCouple(Dan, [], null)] };
        var fay = Link("I4", "Fay Ashford");
        var evan = Someone(Evan) with { Siblings = [Dan, fay] };

        Assert.Equal("I3", Choose(dan, amy, evan, Someone(fay) with { Siblings = [Evan] })[0].Next?.Person.GrampsId);
        Assert.Equal("I2", Choose(dan with { Siblings = [] }, amy)[0].Next?.Person.GrampsId);
    }

    [Theory]
    [InlineData("Dan James Ashford", "Ashford", "Dan")]
    [InlineData("D James Ashford", "Ashford", "D James Ashford")]
    [InlineData("J. Ashford", "Ashford", "J. Ashford")]
    [InlineData("Ashford", "Ashford", "Ashford")]
    [InlineData("Dan van der Stone", "van der Stone", "Dan")]
    [InlineData("van der Stone", "van der Stone", "van der Stone")]
    [InlineData("Dan of the Mill", null, "Dan of the Mill")]
    public void A_short_name_is_used_only_if_it_is_clearly_a_given_name(string name, string? surname, string expected) =>
        Assert.Equal(expected, NextPersonChooser.FindShortName(Someone(Link("I1", name)) with { Surname = surname }));

    [Fact]
    public void Sample_pages_lead_only_to_relatives_who_have_died()
    {
        var site = Samples.ReadWebsiteFamily().Site;
        var people = site.People.ToDictionary(person => person.Link.GrampsId);

        Assert.Contains(site.People, person => person.IsTreatedAsLiving && person.Next is not null);
        Assert.All(site.People.Where(person => person.Next is not null), person => Assert.False(people[person.Next!.Person.GrampsId].IsTreatedAsLiving));
        Assert.All(site.People, person => Assert.Equal(person.Next is not null, PersonPage.Render(person, site).ToString().Contains("class=\"next-person ")));
    }

    [Fact]
    public void A_family_leads_to_the_child_with_the_most_to_show_and_then_to_the_couple()
    {
        var fay = Link("I4", "Fay Ashford");
        var family = Family([Dan, Amy], [Evan, fay]) with { Marriage = new PublishedMarriage(new SingleYear(1927, IsAbout: true), null) };
        var quiet = Someone(Evan) with { Summary = null };

        Assert.Equal(new NextPerson(fay, "Dan and Amy’s daughter"), ChooseFor(family, Someone(Dan), Someone(Amy), Someone(Evan), Someone(fay) with { Notes = [new PublishedNote("A note", [])] }));
        Assert.Equal(new NextPerson(Amy, "who married Dan in about 1927"), ChooseFor(family, Someone(Dan) with { IsTreatedAsLiving = true }, Someone(Amy), quiet, quiet with { Link = fay }));
        Assert.Null(ChooseFor(family, Someone(Dan) with { Summary = null }, Someone(Amy) with { Summary = null }, quiet, quiet with { Link = fay }));
    }

    [Fact]
    public void A_single_parent_is_described_by_their_children()
    {
        var fay = Link("I4", "Fay Ashford");
        PublishedPerson[] people = [Someone(Amy), Someone(Evan) with { IsTreatedAsLiving = true }, Someone(fay) with { IsTreatedAsLiving = true }];

        Assert.Equal("Evan’s mother", ChooseFor(Family([Amy], [Evan]), people)?.Connection);
        Assert.Equal("mother of 2 children", ChooseFor(Family([Amy], [Evan, fay]), people)?.Connection);
        Assert.Equal("the parent in this family", ChooseFor(Family([Amy], [Evan with { Relationship = Relationship.OfChild(RelationshipKind.Step) }]), people)?.Connection);
    }

    [Fact]
    public void A_withheld_name_is_not_used_as_a_name()
    {
        var hidden = Someone(Link("I1", PublishedSite.NameWithheld)) with { HasPublicName = false, Surname = null, Parents = [Amy] };

        Assert.Equal("their parent", Choose(hidden, Someone(Amy))[0].Next?.Connection);
        Assert.Equal("their daughter", ChooseFor(Family([hidden.Link], [Evan]), hidden, Someone(Evan))?.Connection);
    }

    [Fact]
    public void Sample_pages_show_a_photo_of_whoever_they_lead_to_even_if_the_page_is_of_someone_living()
    {
        var site = Samples.ReadWebsiteFamily().Site;
        var people = site.People.ToDictionary(person => person.Link.GrampsId);

        Assert.Contains(site.People, person => person.IsTreatedAsLiving && person.Next is { } next && people[next.Person.GrampsId].Portrait is not null);
        Assert.Contains(site.Families, family => family.Next is not null);
        var pages = site.People.Select(person => (person.Next, Html: PersonPage.Render(person, site).ToString()))
            .Concat(site.Families.Select(family => (family.Next, Html: FamilyPage.Render(family, site).ToString())));
        Assert.All(pages, page =>
        {
            var parts = page.Html.Split("class=\"next-person ");
            Assert.Equal(page.Next is null ? 1 : 2, parts.Length);
            if (page.Next is { } next)
            {
                Assert.False(people[next.Person.GrampsId].IsTreatedAsLiving);
                Assert.Equal(people[next.Person.GrampsId].Portrait is not null, parts[1].Split("</a>")[0].Contains("<img"));
            }
        });
    }

    private static NextPerson? ChooseFor(PublishedFamily family, params PublishedPerson[] people) =>
        NextPersonChooser.AddTo([family], people.Select(person => person with { Gender = Gender.Female }).ToList())[0].Next;

    private static PublishedFamily Family(PersonLink[] partners, PersonLink[] children) => new()
    {
        GrampsId = "F1",
        Page = new PageLink("families/F1.html", "A family"),
        Line = null,
        Partners = partners,
        Children = children,
    };

    private static List<PublishedPerson> Choose(params PublishedPerson[] people) => NextPersonChooser.AddTo(people);

    private static PersonLink Link(string id, string name) => new(id, name, null, null);

    private static PublishedPerson Someone(PersonLink link, Gender gender = Gender.Unknown) => new()
    {
        Link = link,
        Gender = gender,
        Surname = link.Name.Split(' ')[^1],
        HasPublicName = true,
        Summary = "Carpenter.",
        Parents = [],
        ParentFamilies = [],
        Couples = [],
        Siblings = [],
        HalfSiblings = [],
    };
}
