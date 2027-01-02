using System.Text.RegularExpressions;
using Forebears.Generator.Model;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Everything the website may show. Page templates receive only these types, never the family tree itself,
/// so they have no way to show a private record or a living person's details.
/// </summary>
/// <param name="CurrentYear">The year the site was built.</param>
/// <param name="Withheld">What was left out and why. For the owner's report only.</param>
public sealed record PublishedSite(
    string SiteName,
    string CorrectionsEmailAddress,
    int CurrentYear,
    IReadOnlyList<FamilyLine> Lines,
    IReadOnlyList<PublishedPerson> People,
    IReadOnlyList<PublishedFamily> Families,
    IReadOnlyList<PublishedPlace> Places,
    IReadOnlyList<PublishedSource> Sources,
    IReadOnlyList<PublishedImagePage> ImagePages,
    IReadOnlyList<ImageToCopy> Images,
    IReadOnlyList<WithheldItem> Withheld)
{
    /// <summary>Shown in place of the name of someone private.</summary>
    public const string NameWithheld = "Name withheld";

    /// <summary>The life dates of someone who has died without any recorded. The tree's cards leave these words out, so tree.ts has them too.</summary>
    public const string DatesNotKnown = "Dates not known";

    /// <summary>The person the tree opens on for readers who have not chosen a side, or chose everyone.</summary>
    public required PersonLink TreeStart { get; init; }

    /// <summary>The person the tree opens on for each side, in the same order as the lines.</summary>
    public required IReadOnlyList<PersonLink> TreeStartsByLine { get; init; }

    public IReadOnlyList<PublishedSurname> Surnames { get; } = PublishedSurname.GroupPeople(People);

    /// <summary>Always null for a living person, because their own page has no portrait.</summary>
    public PublishedPortrait? FindPortrait(PersonLink person) => FindPerson(person)?.Portrait;

    public PublishedPerson? FindPerson(PersonLink person) => People.FirstOrDefault(other => other.Link.GrampsId == person.GrampsId);
}

/// <param name="Path">The page's path from the top of the site, such as "places/P0001.html".</param>
public sealed record PageLink(string Path, string Title);

/// <summary>Someone's own page. For a living person, everything after the gender and family links is empty.</summary>
public sealed record PublishedPerson
{
    public required PersonLink Link { get; init; }

    /// <summary>Null if no surname is recorded.</summary>
    public string? Surname { get; init; }

    /// <summary>False if the person's name is private, so there is nothing to list or search for.</summary>
    public bool HasPublicName { get; init; }

    /// <summary>True if the person is or may be living, so their page must say why it shows so little.</summary>
    public bool IsTreatedAsLiving { get; init; }

    /// <summary>Nicknames and married names, for search. Empty for a living person.</summary>
    public IReadOnlyList<string> OtherNames { get; init; } = [];

    /// <summary>For words such as "grandmother". Unknown for a living person whose name is private.</summary>
    public Gender Gender { get; init; }

    public required IReadOnlyList<PersonLink> Parents { get; init; }

    /// <summary>The families this person grew up in, if their pages have more to show than names.</summary>
    public required IReadOnlyList<PageLink> ParentFamilies { get; init; }

    public required IReadOnlyList<PublishedCouple> Couples { get; init; }

    /// <summary>Full siblings, and others who grew up in the same family.</summary>
    public required IReadOnlyList<PersonLink> Siblings { get; init; }

    public required IReadOnlyList<HalfSiblingGroup> HalfSiblings { get; init; }

    public PublishedPortrait? Portrait { get; init; }

    /// <summary>A sentence or two to introduce them. Null if the records say too little.</summary>
    public string? Summary { get; init; }

    public IReadOnlyList<PublishedEvent> Events { get; init; } = [];

    public IReadOnlyList<PublishedImage> Photos { get; init; } = [];

    public IReadOnlyList<PublishedNote> Notes { get; init; } = [];

    public IReadOnlyList<FamilyNotes> NotesAboutFamilies { get; init; } = [];

    public IReadOnlyList<PublishedDocument> Documents { get; init; } = [];

    /// <summary>The relative their page leads on to. Null if no close relative who has died has more to show than a name.</summary>
    public NextPerson? Next { get; init; }
}

/// <param name="Connection">How they are related to the person or couple whose page it is, such as "who married Arthur in 1927" or "William and Edith’s son".</param>
public sealed record NextPerson(PersonLink Person, string Connection);

/// <param name="Parents">The couple's names, one of whom is a parent of the person whose page this is.</param>
public sealed record HalfSiblingGroup(string Parents, IReadOnlyList<PersonLink> People);

/// <param name="Family">The couple's names.</param>
public sealed record FamilyNotes(string Family, IReadOnlyList<PublishedNote> Notes);

/// <param name="Dates">Null for a living person.</param>
/// <param name="Line">The person's main line, or null if they have none.</param>
/// <param name="Relationship">One of the <see cref="RelationshipWords"/>, or a phrase with more detail. Null for the usual relationship, by birth.</param>
public sealed record PersonLink(string GrampsId, string Name, string? Dates, FamilyLine? Line, string? Relationship = null)
{
    public PageLink Page => new(PageName.ForPerson(GrampsId), Name);

    /// <summary>Every branch the person belongs to, not only their main line.</summary>
    public BranchNumbers Branches { get; init; }

    /// <summary>By birth or adoption. Step and foster relatives are left out of brief lists, because their place in the family takes more explaining.</summary>
    public bool IsOwnFamily => Relationship is null or RelationshipWords.Adopted or RelationshipWords.AdoptiveParent;
}

/// <summary>
/// The words for a relationship that is not by birth. Pages show them, and the tree's scripts compare against them
/// (relationship.ts and tree-view.ts), so change them in both places.
/// </summary>
public static class RelationshipWords
{
    public const string Adopted = "adopted";
    public const string AdoptiveParent = "adoptive parent";
    public const string Stepchild = "stepchild";
    public const string Stepparent = "stepparent";
    public const string FosterChild = "foster child";
    public const string FosterParent = "foster parent";
}

/// <summary>One side of the family.</summary>
/// <param name="Number">The line's position in the settings, from 1.</param>
public sealed record FamilyLine(int Number, string Name)
{
    public LineColour Colour { get; init; }

    /// <summary>The heading of the line's home page: "Ashford Family" for "Ashford Line" or "Ashford family". Other names stay as they are.</summary>
    public string FamilyName { get; } = Regex.Replace(Name.Trim(), @"(\s+(family|line))+$", " Family", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}

/// <param name="Partner">Null if there is no partner to show.</param>
/// <param name="FamilyPage">Null if the family's page has nothing more to show than names.</param>
public sealed record PublishedCouple(PersonLink? Partner, IReadOnlyList<PersonLink> Children, PageLink? FamilyPage);

/// <summary>A couple, or a single parent, and their children. If a partner is living, all it has after the children is the years of births, adoptions and marriages.</summary>
public sealed record PublishedFamily
{
    public required string GrampsId { get; init; }

    public required PageLink Page { get; init; }

    /// <summary>The line the children carry, or the partners' line if the children do not settle it.</summary>
    public required FamilyLine? Line { get; init; }

    public required IReadOnlyList<PersonLink> Partners { get; init; }

    public required IReadOnlyList<PersonLink> Children { get; init; }

    /// <summary>True if a partner is or may be living, so the page must say why it shows so little.</summary>
    public bool HasLivingPartner { get; init; }

    /// <summary>Null if no marriage is recorded, or if it may not be shown.</summary>
    public PublishedMarriage? Marriage { get; init; }

    public BranchNumbers Branches => BranchNumbers.Combine(Partners.Concat(Children).Select(person => person.Branches));

    public IReadOnlyList<PublishedEvent> Events { get; init; } = [];

    public IReadOnlyList<PublishedImage> Photos { get; init; } = [];

    public IReadOnlyList<PublishedNote> Notes { get; init; } = [];

    public IReadOnlyList<PublishedDocument> Documents { get; init; } = [];

    /// <summary>The child or partner the page leads on to. Null if none who has died has more to show than a name.</summary>
    public NextPerson? Next { get; init; }
}

/// <summary>A marriage in brief, for the top of the couple's page. Their timeline has it in full.</summary>
/// <param name="Year">Such as "1927" or "about 1927". Null if the date is anything less simple.</param>
/// <param name="Town">The town or larger place, such as "Wattle Creek, New South Wales".</param>
public sealed record PublishedMarriage(string? Year, string? Town);

/// <param name="EnclosedBy">The larger places it is in, nearest first.</param>
/// <param name="PlacesWithin">Smaller places directly inside it that also have pages.</param>
public sealed record PublishedPlace(
    string GrampsId,
    PageLink Page,
    IReadOnlyList<PageLink> EnclosedBy,
    IReadOnlyList<PageLink> PlacesWithin,
    IReadOnlyList<PublishedPlaceEvent> Events,
    IReadOnlyList<PublishedImage> Photos,
    IReadOnlyList<PublishedNote> Notes,
    IReadOnlyList<PublishedDocument> Documents)
{
    public string Name => Page.Title;

    /// <summary>Where it goes on a map, which may be the town around it. Null if it is known only roughly.</summary>
    public MapPin? Pin { get; init; }

    /// <summary>The branches of everyone with an event here, or in a smaller place within it.</summary>
    public BranchNumbers Branches { get; init; }
}

/// <param name="People">Everyone the event belongs to, such as both partners in a marriage.</param>
public sealed record PublishedPlaceEvent(string Title, IReadOnlyList<PersonLink> People, string? Date, string? Description);

public sealed record PublishedSource(
    string GrampsId,
    PageLink Page,
    string? Author,
    string? PublicationDetails,
    IReadOnlyList<PublishedMention> Mentions,
    IReadOnlyList<PublishedImage> Scans,
    IReadOnlyList<PublishedNote> Notes)
{
    /// <summary>Whether the title names someone living or private, so that the page can say so.</summary>
    public bool NamesHiddenPerson { get; init; }
}

/// <summary>One part of a source, and the people, families and places it tells us about.</summary>
/// <param name="Citation">Null if Gramps does not say which part of the source was used.</param>
public sealed record PublishedMention(PublishedCitation? Citation, IReadOnlyList<PageLink> Pages);

/// <param name="Own">The place itself, with the street if it is a house number, such as "8 Nut Street".</param>
/// <param name="Town">The town around it or, for a town, the next larger place. Null if nothing is around it.</param>
/// <param name="Around">Every larger place after <paramref name="Own"/>, such as "Gorton, Manchester, England".</param>
/// <param name="Country">Null if it is not known.</param>
public sealed record PlaceName(string Own, string? Town, string? Around, string? Country)
{
    public string Short => Town is null ? Own : $"{Own}, {Town}";
}

/// <param name="Kind">What it is. Use this to decide anything, because the title is only for readers.</param>
/// <param name="Partner">For an event the person shared with a partner, such as a marriage.</param>
public sealed record PublishedEvent(EventKind Kind, string Title, PersonLink? Partner, string? Date, PageLink? Place, string? Description, IReadOnlyList<PublishedNote> Notes)
{
    /// <summary>The name of its place in parts, for where the full name is too long. Null if there is no place.</summary>
    public PlaceName? PlaceName { get; init; }

    /// <summary>Where it goes on a map. Null if there is no place, or it is known only roughly.</summary>
    public MapPin? Pin { get; init; }

    /// <summary>The child it happened to, for an event such as a birth on a parent's or family's page.</summary>
    public PersonLink? Child { get; init; }

    /// <summary>
    /// The other main participants, oldest first, on a person's page. Anyone living or private is left out, and
    /// nothing else here may hint that they were there.
    /// </summary>
    public IReadOnlyList<PersonLink> SharedWith { get; init; } = [];

    /// <summary>Null if the event has no clear year, so it cannot be placed on a timeline.</summary>
    public int? Year { get; init; }

    /// <summary>When it happened or, for a period, when it began, as written in the record. Null if that is not clear.</summary>
    public DayRange? Start { get; init; }

    /// <summary>When a period ended. Null for anything that is not a period.</summary>
    public DayRange? End { get; init; }

    public bool IsPeriod => End is not null;

    /// <summary>The marriage of the person or couple whose page it is on, and not of a child.</summary>
    public bool IsMarriage => Kind == EventKind.Marriage && Child is null;

    /// <summary>The birth or death of the person whose page it is on, and only if it has a date.</summary>
    public bool IsBirth { get; init; }

    public bool IsDeath { get; init; }

    /// <summary>The person's age or, for a period, their age when it began. Null if it is not known or does not apply.</summary>
    public int? Age { get; init; }

    public bool IsAfterDeath { get; init; }

    /// <summary>Photos attached to the event itself. The page's photos include the same ones.</summary>
    public IReadOnlyList<PublishedImage> Photos { get; init; } = [];

    /// <summary>What backs this event up. The page's documents include the same sources.</summary>
    public IReadOnlyList<PublishedDocument> Sources { get; init; } = [];
}

/// <param name="FileName">The published file's name, which never includes the original name.</param>
public sealed record PublishedImage(string FileName, string? Caption, int Width, int Height)
{
    private string Name => Path.GetFileNameWithoutExtension(FileName);

    public string PagePath => $"images/{Name}.html";

    /// <summary>The photo's address on a page that shows it, so that a link back returns to the same photo.</summary>
    public string PhotoId => $"photo-{Name}";

    /// <summary>The file for ordinary pages: a smaller copy if the image is large, or the image itself.</summary>
    public string SmallFileName => SmallImageMaker.IsNeeded(Width, Height, SmallImageMaker.SmallSize) ? $"{Name}-small.jpg" : FileName;

    /// <summary>The file for places that show many images at once.</summary>
    public string ThumbnailFileName => SmallImageMaker.IsNeeded(Width, Height, SmallImageMaker.ThumbnailSize) ? $"{Name}-thumbnail.jpg" : FileName;
}

/// <param name="IsScan">Scans are shown larger than photos, so that their writing can be read.</param>
/// <param name="UsedOn">Every page that shows the image, so readers can find their way back.</param>
/// <param name="Branches">Null if only sources use the image, because sources belong to no branch.</param>
/// <param name="Line">Null unless every person and family whose page shows the image has the same line.</param>
/// <param name="Albums">The image's place among the photos of each page that has it in its Photos section.</param>
public sealed record PublishedImagePage(
    PublishedImage Image,
    string Title,
    bool IsScan,
    IReadOnlyList<PageLink> UsedOn,
    BranchNumbers? Branches,
    FamilyLine? Line,
    IReadOnlyList<AlbumPosition> Albums);

/// <param name="Page">The page whose photos these are.</param>
/// <param name="Number">The photo's position, from 1.</param>
public sealed record AlbumPosition(PageLink Page, int Number, int Count, PublishedImage? Previous, PublishedImage? Next);

public sealed record PublishedDocument(PageLink Source, string? Author, string? PublicationDetails, IReadOnlyList<PublishedCitation> Citations, IReadOnlyList<PublishedImage> Scans)
{
    /// <summary>Whether the title names someone living or private, so that the page can say so.</summary>
    public bool NamesHiddenPerson { get; init; }
}

/// <param name="Title">Such as "Page 3" or "Interview with Beatrice Birch". Gramps calls it the page.</param>
public sealed record PublishedCitation(string? Date, string? Title, IReadOnlyList<PublishedNote> Notes)
{
    /// <summary>Whether the title names someone living or private, so that the page can say so.</summary>
    public bool NamesHiddenPerson { get; init; }
}

/// <param name="FileName">A file of its own if the owner chose part of a photo, or else the photo's small file.</param>
/// <param name="ThumbnailFileName">The same picture for places that show many faces at once.</param>
public sealed record PublishedPortrait(string FileName, string ThumbnailFileName, int Width, int Height, bool IsCropped);

public sealed record ImageToCopy(string SourcePath, PublishedImage Image)
{
    /// <summary>The portraits to cut from this photo.</summary>
    public List<PortraitToCut> Portraits { get; } = [];
}

/// <param name="LongestSide">In pixels.</param>
public sealed record PortraitToCut(string FileName, PhotoCrop Crop, int LongestSide);

public enum WithheldKind
{
    PhotoOrScan,
    Text,

    /// <summary>An event that is not on the website, because it belongs to someone living or private.</summary>
    SharedEvent,

    /// <summary>An event that is on the website, but without someone living or private who was there.</summary>
    UnnamedAtSharedEvent,

    /// <summary>A source that is on the website, although its title names someone living or private.</summary>
    ShownSourceTitle,

    /// <summary>A citation that is on the website, although its title names someone living or private.</summary>
    ShownCitationTitle,
}

/// <summary>Something for the owner to check, because it was left out or because it mentions someone living or private.</summary>
public sealed record WithheldItem(WithheldKind Kind, string Item, string Reason)
{
    /// <summary>False for the kinds that are on the website all the same.</summary>
    public bool IsLeftOut => Kind is WithheldKind.PhotoOrScan or WithheldKind.Text or WithheldKind.SharedEvent;
}
