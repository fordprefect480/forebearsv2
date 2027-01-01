using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public static class PersonPage
{
    private const int MostNearestNames = 3;
    public const int FewestPixelsToFill = 240;
    private const double NarrowestShape = 0.7;
    private const double WidestShape = 1.3;

    /// <summary>States the general rule, not that this person is living, because anyone whose status is unsure is treated as living.</summary>
    public static readonly Html PrivacyStrip = Html.Of($"""<p class="privacy-strip"><span>Details of living people are kept private</span></p>""");

    public static Html Render(PublishedPerson person, PublishedSite site) => PageParts.RenderPage(
        site,
        person.Link.Page,
        person.Link.GrampsId,
        person.Link.Line,
        RenderIntroduction(person, site),
        [
            new PageSection("timeline", "Timeline", "Timeline", PageParts.RenderTimeline(person.Events, person.Link.Page)),
            new PageSection("map", "Map", "Map", LifeMapParts.Render(person)),
            new PageSection("notes", "Notes", "Notes", RenderNotes(person)),
            new PageSection("photos", "Photos", "Photos", PageParts.RenderPhotos(person.Photos, person.Link.Page)),
            new PageSection("family", "Close family", "Family", RenderFamily(person, person.Link.Line)),
            new PageSection("evidence", "Evidence", "Evidence", PageParts.RenderDocuments(person.Documents)),
        ],
        person.Link.Branches,
        person.IsTreatedAsLiving ? PrivacyStrip : null,
        startsWithTabs: true,
        asksForPhoto: person is { IsTreatedAsLiving: false, Portrait: null },
        ending: Html.IfAny(person.Next, next => PageParts.RenderNextPerson(next, site)));

    /// <summary>The person before anything else: their name, their life in a sentence or two, and their photo.</summary>
    private static Html RenderIntroduction(PublishedPerson person, PublishedSite site) => Html.Of($"""
        <div class="opening">
        <div class="opening-words">
        {Html.IfAny(person.Link.Line, PageParts.RenderPageLine)}
        <h1>{person.Link.Name}</h1>
        {Html.IfAny(person.Link.Dates, dates => Html.Of($"""<p class="life-dates">{dates}</p>"""))}
        {Html.IfAny(person.Summary, summary => Html.Of($"""<p class="summary">{summary}</p>"""))}
        </div>
        {Html.IfAny(person.Portrait, portrait => RenderPortrait(portrait, person.Link.Name, PageParts.PathToRoot))}
        </div>
        {(person.IsTreatedAsLiving ? Html.Empty : RenderNearestFamily(person, site))}
        {RenderRelationship(person)}
        """);

    /// <summary>Filled in by the browser for a reader who has said who they are, and hidden for everyone else.</summary>
    private static Html RenderRelationship(PublishedPerson person) => Html.Of($"""
        <p class="relationship" id="relationship" data-person="{person.Link.GrampsId}" hidden></p>
        {(person.IsTreatedAsLiving && person.HasPublicName ? RenderThisIsMe(person.Link) : Html.Empty)}
        <script src="{PageParts.PathToRoot}assets/scripts/relationship.js"></script>
        <script src="{PageParts.PathToRoot}assets/scripts/this-is-me.js" data-tree="{PageParts.PathToRoot}{TreePage.DataPath}"></script>
        """);

    /// <summary>Only living people can be reading. It is hidden once a reader has said who they are.</summary>
    private static Html RenderThisIsMe(PersonLink person) => Html.Of($"""
        <p class="this-is-me" id="this-is-me" data-name="{person.Name}"{Html.IfAny(person.Line, line => Html.Of($" data-line=\"{line.Number}\""))} data-sides="{string.Join(" ", person.Branches.ToList())}" hidden><button class="quiet-button" type="button">This is me</button></p>
        """);

    /// <summary>A photo with too few pixels to fill the space is shown at about its own size.</summary>
    public static Html RenderPortrait(PublishedPortrait portrait, string name, string pathToRoot) => Html.Of($"""
        <div class="opening-photo{(portrait.Width < FewestPixelsToFill ? " small-photo" : "")}" style="{DescribeShape(portrait)}">
        <img src="{PageParts.PortraitPath(portrait, pathToRoot)}" width="{portrait.Width}" height="{portrait.Height}" alt="{name}">
        </div>
        """);

    private static string DescribeShape(PublishedPortrait portrait) => string.Create(
        CultureInfo.InvariantCulture,
        $"--shape: {Math.Clamp((double)portrait.Width / portrait.Height, NarrowestShape, WidestShape):0.###}; --photo-width: {portrait.Width}px");

    /// <summary>The closest family in brief. Living people have only their family lists, so they do not need it.</summary>
    private static Html RenderNearestFamily(PublishedPerson person, PublishedSite site)
    {
        var children = person.Couples.SelectMany(couple => couple.Children).Where(IsOwnFamily).DistinctBy(child => child.GrampsId).ToList();
        var partners = person.Couples.Select(couple => couple.Partner).OfType<PersonLink>().DistinctBy(partner => partner.GrampsId).ToList();
        var parents = person.Parents.Where(IsOwnFamily).ToList();
        var siblings = person.Siblings.Where(IsOwnFamily).ToList();
        var groups = Html.Join(
        [
            RenderNearest(parents.Count == 1 ? "Parent" : "Parents", parents),
            RenderNearest(partners.Count == 1 ? "Partner" : "Partners", partners),
            RenderNearest(children.Count == 1 ? "Child" : "Children", children),
            RenderNearest("Brothers and sisters", siblings),
        ]);
        return groups.IsEmpty ? Html.Empty : Html.Of($"""
            <dl class="nearest">
            {groups}
            </dl>
            """);

        Html RenderNearest(string heading, List<PersonLink> people) => people.Count == 0 ? Html.Empty : Html.Of($"""
            <div>
            <dt>{heading}</dt>
            <dd>{(people.Count > MostNearestNames
                ? Html.Of($"""<a href="#family">{people.Count}<span class="for-screen-readers"> {heading.ToLowerInvariant()}</span></a>""")
                : Html.Join(people.Select(RenderNearestName)))}</dd>
            </div>

            """);

        // The name follows, so the face needs no description of its own.
        Html RenderNearestName(PersonLink relative) => Html.Of($"""
            <a href="{PageParts.PathToRoot}{relative.Page.Path}">{Html.IfAny(site.People.FirstOrDefault(other => other.Link.GrampsId == relative.GrampsId)?.Portrait, portrait => Html.Of($"""<img src="{PageParts.PortraitPath(portrait)}" width="{portrait.Width}" height="{portrait.Height}" loading="lazy" alt="">"""))}<span>{relative.Name}</span></a>

            """);
    }

    /// <summary>Leaves out step and foster relatives, whose place in the family takes more explaining than there is room for.</summary>
    private static bool IsOwnFamily(PersonLink relative) => relative.Relationship is null or "adopted" or "adoptive parent";

    private static Html RenderFamily(PublishedPerson person, FamilyLine? pageLine)
    {
        var groups = new List<Html>();
        if (person.Parents.Count > 0)
        {
            groups.Add(RenderGroup(RenderParents(person, pageLine), person.ParentFamilies));
        }

        groups.AddRange(person.Couples.Select(couple => RenderCouple(couple, person.Couples.Count > 1, pageLine)));
        groups.Add(PageParts.RenderPeople("Brothers and sisters", person.Siblings, pageLine));
        groups.AddRange(person.HalfSiblings.Select(group =>
            PageParts.RenderPeople("Half-brothers and half-sisters", group.People, pageLine, $"Children of {group.Parents}")));
        var content = Html.Join(groups);
        return content.IsEmpty ? Html.Of($"<p>No close family is recorded.</p>") : Html.Of($"""
            {content}
            <p class="see-tree needs-script"><a href="{PageParts.PathToRoot}{PageLayout.TreePath}#person={person.Link.GrampsId}">See {person.Link.Name} in the tree</a></p>
            """);
    }

    private static Html RenderParents(PublishedPerson person, FamilyLine? pageLine) =>
        PageParts.RenderPeople(person.Parents.Count == 1 ? "Parent" : "Parents", person.Parents, pageLine);

    /// <summary>Keeps a partner and the children of that couple together, so each family reads as one group.</summary>
    private static Html RenderCouple(PublishedCouple couple, bool hasSeveralCouples, FamilyLine? pageLine)
    {
        var childWord = couple.Children.Count == 1 ? "child" : "children";
        var isBlendedFamily = couple.Children.Any(child => child.Relationship is "stepchild" or "foster child");
        var childrenHeading = isBlendedFamily ? "Children in this family"
            : couple.Partner is not null ? $"Their {childWord}"
            : hasSeveralCouples ? $"Other {childWord}"
            : couple.Children.Count == 1 ? "Child" : "Children";
        return RenderGroup(
            Html.Of($"""
                {PageParts.RenderPeople("Partner", couple.Partner is null ? [] : [couple.Partner], pageLine)}
                {PageParts.RenderPeople(childrenHeading, couple.Children, pageLine)}
                """),
            couple.FamilyPage is null ? [] : [couple.FamilyPage]);
    }

    private static Html RenderNotes(PublishedPerson person) => Html.Of($"""
        {PageParts.RenderNotes(person.Notes, person.Link.Page)}
        {Html.Each(person.NotesAboutFamilies, family => Html.Of($"""
        <h3 class="notes-heading">About {family.Family}</h3>
        {PageParts.RenderNotes(family.Notes, person.Link.Page)}

        """))}
        """);

    private static Html RenderGroup(Html rows, IReadOnlyList<PageLink> familyPages) => Html.Of($"""
        <div class="family-group">
        {rows}
        {Html.Each(familyPages, page => Html.Of($"""
        <p class="family-link"><a href="{PageParts.PathToRoot}{page.Path}" aria-label="More about this family: {page.Title}">More about this family</a></p>

        """))}
        </div>

        """);
}
