using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>
/// Checks text, notes, photos and sources against the privacy rules, whichever page they are for.
/// It lists everything it holds back.
/// </summary>
internal sealed class AttachmentPublisher
{
    private readonly FamilyTree tree;
    private readonly MediaFolder? mediaFolder;
    private readonly Func<Person, PersonLink?> findLinkInNote;
    private readonly Dictionary<string, Person> peopleByHandle;
    private readonly HiddenNameDetector hiddenNames;

    /// <summary>Why each hidden photo, scan or note is hidden, by its handle.</summary>
    private readonly IReadOnlyDictionary<string, string> hiddenAttachments;
    private readonly Dictionary<string, PublishedImage?> imagesByHandle = [];
    private readonly List<(Source Source, PublishedDocument Document, string? CitationId, PublishedCitation? Citation, PageLink Page)> sourceUses = [];

    public AttachmentPublisher(
        FamilyTree tree,
        IReadOnlySet<Person> livingPeople,
        IReadOnlyCollection<Person> hiddenPeople,
        MediaFolder? mediaFolder,
        Func<Person, PersonLink?> findLinkInNote)
    {
        this.tree = tree;
        this.mediaFolder = mediaFolder;
        this.findLinkInNote = findLinkInNote;
        peopleByHandle = tree.People.Where(person => person.Handle.Length > 0).ToDictionary(person => person.Handle);
        hiddenNames = new HiddenNameDetector(hiddenPeople, tree.People.Except(hiddenPeople));
        hiddenAttachments = FindHiddenAttachments(tree, livingPeople, hiddenNames);
    }

    public List<ImageToCopy> ImagesToCopy { get; } = [];

    public List<WithheldItem> Withheld { get; } = [];

    public void Withhold(WithheldKind kind, string item, string reason) => Withheld.Add(new WithheldItem(kind, item, reason));

    /// <summary>
    /// Adds the scans of any source whose title names someone hidden. The scan is probably about them, and it cannot be
    /// read to check. It is hidden everywhere, in case it is also attached to something else.
    /// </summary>
    private static Dictionary<string, string> FindHiddenAttachments(FamilyTree tree, IReadOnlySet<Person> livingPeople, HiddenNameDetector hiddenNames)
    {
        var reasonsByHandle = new Dictionary<string, string>(HiddenAttachmentFinder.Find(tree, livingPeople));
        var mediaBySource = tree.Sources.Select(source => (Source: source, source.Attachments.Media))
            .Concat(tree.Citations.Select(citation => (citation.Source, citation.Attachments.Media)));
        foreach (var (source, media) in mediaBySource)
        {
            if (source.Title is not null && hiddenNames.FindIn(source.Title) is { } person)
            {
                foreach (var item in media)
                {
                    reasonsByHandle.TryAdd(item.Handle, $"the title of its source, {source.GrampsId}, names {DescribeHiddenPerson(person)}");
                }
            }
        }

        return reasonsByHandle;
    }

    public List<PublishedNote> PublishNotes(IEnumerable<Note> notes)
    {
        var published = new List<PublishedNote>();
        foreach (var note in notes.DistinctBy(note => note.Handle).Where(note => !note.IsPrivate))
        {
            if (hiddenAttachments.TryGetValue(note.Handle, out var reason))
            {
                Withhold(WithheldKind.Text, $"Note {note.GrampsId}", reason);
            }
            else if (PublishText(note.Text, $"Note {note.GrampsId}") is { } text)
            {
                published.Add(new PublishedNote(text, FindPeople(note, text)));
            }
        }

        return published;
    }

    /// <param name="shown">The note's text, which is shorter than it was if a OneDrive link was left out.</param>
    private List<PersonMention> FindPeople(Note note, string shown)
    {
        var mentions = new List<PersonMention>();
        foreach (var link in note.LinksToPeople)
        {
            if (peopleByHandle.TryGetValue(link.PersonHandle, out var person)
                && findLinkInNote(person) is { } personLink
                && FindSamePlace(link) is { } start)
            {
                mentions.Add(new PersonMention(start, link.Length, personLink));
            }
        }

        return mentions;

        // The same words can appear more than once, so count which of them is linked.
        int? FindSamePlace(NoteLink link)
        {
            if (shown == note.Text)
            {
                return link.Start;
            }

            var words = note.Text.Substring(link.Start, link.Length);
            var before = FindAll(note.Text, words);
            var after = FindAll(shown, words);
            return before.Count == after.Count && before.IndexOf(link.Start) is >= 0 and var index ? after[index] : null;
        }
    }

    private static List<int> FindAll(string text, string words)
    {
        var positions = new List<int>();
        for (var start = text.IndexOf(words, StringComparison.Ordinal); start >= 0; start = text.IndexOf(words, start + words.Length, StringComparison.Ordinal))
        {
            positions.Add(start);
        }

        return positions;
    }

    /// <summary>
    /// Groups citations by source, and remembers which page used each source. Every source is listed unless it is
    /// marked private, even if its title names someone living or private. Its scans are then left out, and its other text and notes
    /// are still checked.
    /// </summary>
    public List<PublishedDocument> PublishDocuments(IEnumerable<Citation> citations, PageLink page) =>
        CreateDocuments(citations, page);

    /// <summary>
    /// Groups the citations of one event by source. The page's own documents include them too, so which page used
    /// each source is not remembered again here.
    /// </summary>
    public List<PublishedDocument> PublishEventSources(LifeEvent lifeEvent) => CreateDocuments(lifeEvent.Attachments.Citations, page: null);

    /// <param name="page">The page to remember as using each source, or null to remember nothing.</param>
    private List<PublishedDocument> CreateDocuments(IEnumerable<Citation> citations, PageLink? page) => citations
        .Where(citation => !citation.IsPrivate && !citation.Source.IsPrivate)
        .DistinctBy(citation => citation.GrampsId)
        .GroupBy(citation => citation.Source.GrampsId)
        .Select(group =>
        {
            var source = group.First().Source;
            var name = $"source {source.GrampsId}";
            var (title, namesHiddenPerson) = PublishTitle(source.Title, WithheldKind.ShownSourceTitle, $"Source {source.GrampsId}");

            var citationDetails = group
                .Select(citation => (citation.GrampsId, Details: PublishCitation(citation)))
                .Where(citation => citation.Details.Date is not null || citation.Details.Title is not null || citation.Details.Notes.Count > 0)
                .ToList();
            var scans = PublishImages(group.SelectMany(citation => citation.Attachments.Media).Concat(source.Attachments.Media));
            var document = new PublishedDocument(
                new PageLink(PageName.ForSource(source.GrampsId), title ?? "Untitled source"),
                PublishText(source.Author, $"The author of {name}"),
                PublishText(source.PublicationDetails, $"The publication details of {name}"),
                citationDetails.Select(citation => citation.Details).ToList(),
                scans)
            {
                NamesHiddenPerson = namesHiddenPerson,
            };
            if (page is not null)
            {
                sourceUses.AddRange(citationDetails.Count == 0
                    ? [(source, document, null, null, page)]
                    : citationDetails.Select(citation => (source, document, (string?)citation.GrampsId, (PublishedCitation?)citation.Details, page)));
            }

            return document;
        })
        .ToList();

    /// <summary>
    /// The title of a source or citation is shown even if it names someone living or private, and the report lists it.
    /// Returns null if nothing is left without any OneDrive links.
    /// </summary>
    private (string? Title, bool NamesHiddenPerson) PublishTitle(string? recorded, WithheldKind kind, string item)
    {
        var title = OneDriveLinks.RemoveFrom(recorded);
        if (string.IsNullOrWhiteSpace(title))
        {
            return (null, false);
        }

        if (hiddenNames.FindIn(title) is not { } person)
        {
            return (title, false);
        }

        Withhold(kind, $"{item} \"{title}\"", DescribeMention(person));
        return (title, true);
    }

    /// <summary>Only the title may name someone living or private. The date and notes are still checked.</summary>
    private PublishedCitation PublishCitation(Citation citation)
    {
        var (title, namesHiddenPerson) = PublishTitle(citation.Page, WithheldKind.ShownCitationTitle, $"Citation {citation.GrampsId}");
        return new PublishedCitation(
            PublishText(TextFormat.CapitaliseFirst(citation.Date?.Text), $"The date of citation {citation.GrampsId}"),
            title,
            PublishNotes(citation.Attachments.Notes))
        {
            NamesHiddenPerson = namesHiddenPerson,
        };
    }

    /// <summary>Only sources used on a published page get a page. Call this after all other pages are made.</summary>
    public List<PublishedSource> CreateSourcePages() => sourceUses
        .GroupBy(use => use.Source.GrampsId)
        .Select(group =>
        {
            var (source, document, _, _, _) = group.First();
            return new PublishedSource(
                source.GrampsId,
                document.Source,
                document.Author,
                document.PublicationDetails,
                group
                    .GroupBy(use => use.CitationId)
                    .Select(uses => new PublishedMention(uses.First().Citation, uses.Select(use => use.Page).Distinct().ToList()))
                    .ToList(),
                group.SelectMany(use => use.Document.Scans).Distinct().ToList(),
                PublishNotes(source.Attachments.Notes))
            {
                NamesHiddenPerson = document.NamesHiddenPerson,
            };
        })
        .OrderBy(source => source.Page.Title, StringComparer.OrdinalIgnoreCase)
        .ToList();

    /// <summary>
    /// Returns the text without any OneDrive links, or null if nothing is left or it names a living or private person.
    /// </summary>
    public string? PublishText(string? text, string description)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (hiddenNames.FindIn(text) is { } person)
        {
            Withhold(WithheldKind.Text, description, DescribeMention(person));
            return null;
        }

        return OneDriveLinks.RemoveFrom(text);
    }

    private static string DescribeMention(Person person) => $"it names {DescribeHiddenPerson(person)}";

    public static string DescribeHiddenPerson(Person person) => $"{person}, who is {(person.IsPrivate ? "private" : "treated as living")}";

    public List<PublishedImage> PublishImages(IEnumerable<MediaItem> media) => media
        .Select(PublishImage)
        .OfType<PublishedImage>()
        .Distinct()
        .ToList();

    /// <summary>Uses the person's first photo that may be shown, or the part of it that the owner chose for them.</summary>
    public PublishedPortrait? PublishPortrait(Person person)
    {
        foreach (var media in person.Attachments.Media)
        {
            if (PublishImage(media) is not { } image)
            {
                continue;
            }

            if (media.Crop is not { } crop)
            {
                return new PublishedPortrait(image.SmallFileName, image.ThumbnailFileName, image.Width, image.Height, IsCropped: false);
            }

            var name = $"{Path.GetFileNameWithoutExtension(image.FileName)}-portrait-{PageName.MakeSafe(person.GrampsId)}";
            var fileName = $"{name}.jpg";
            var (width, height) = SmallImageMaker.FindSize(image.Width, image.Height, SmallImageMaker.SmallSize, crop);
            var portraits = ImagesToCopy.Single(copy => copy.Image == image).Portraits;
            portraits.Add(new PortraitToCut(fileName, crop, SmallImageMaker.SmallSize));
            var thumbnailFileName = fileName;
            if (SmallImageMaker.IsNeeded(width, height, SmallImageMaker.ThumbnailSize))
            {
                thumbnailFileName = $"{name}-thumbnail.jpg";
                portraits.Add(new PortraitToCut(thumbnailFileName, crop, SmallImageMaker.ThumbnailSize));
            }

            return new PublishedPortrait(fileName, thumbnailFileName, width, height, IsCropped: true);
        }

        return null;
    }

    private PublishedImage? PublishImage(MediaItem media)
    {
        if (!imagesByHandle.TryGetValue(media.Handle, out var image))
        {
            image = PrepareImage(media);
            imagesByHandle[media.Handle] = image;
        }

        return image;
    }

    private PublishedImage? PrepareImage(MediaItem media)
    {
        if (mediaFolder is null || FindReasonToHide(media) is not null)
        {
            return null;
        }

        var path = mediaFolder.FindFile(media);
        if (path is null)
        {
            Withhold(WithheldKind.PhotoOrScan, DescribeMedia(media), "the file is not in the media folder");
            return null;
        }

        if (ImageCleaner.Clean(File.ReadAllBytes(path)) is not { } cleanImage)
        {
            Withhold(WithheldKind.PhotoOrScan, DescribeMedia(media), "it is not a JPEG, PNG, TIFF, BMP or GIF that could be cleaned of hidden details");
            return null;
        }

        var fileName = $"{PageName.MakeSafe(media.GrampsId)}.{cleanImage.Extension}";
        // Gramps uses the file name when no description is given, which would make a poor caption.
        var isFileName = media.Description == Path.GetFileNameWithoutExtension(path) || media.Description == Path.GetFileName(path);
        var image = new PublishedImage(fileName, isFileName ? null : OneDriveLinks.RemoveFrom(media.Description), cleanImage.Width, cleanImage.Height);
        ImagesToCopy.Add(new ImageToCopy(path, image));
        return image;
    }

    private string? FindReasonToHide(MediaItem media) =>
        hiddenAttachments.TryGetValue(media.Handle, out var reason) ? reason
        : hiddenNames.FindIn($"{media.Description} | {media.Path}") is { } person ? DescribeMention(person)
        : null;

    public void ListHiddenPhotos()
    {
        foreach (var media in tree.Media)
        {
            if (FindReasonToHide(media) is { } reason)
            {
                Withhold(WithheldKind.PhotoOrScan, DescribeMedia(media), reason);
            }
        }
    }

    private static string DescribeMedia(MediaItem media) => $"{media.GrampsId} \"{media.Description ?? media.Path}\"";
}
