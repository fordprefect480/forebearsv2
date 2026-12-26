using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>Writes the finished website to a folder.</summary>
public static class SiteWriter
{
    /// <summary>Marks a folder as made by this program, so only those are ever cleared.</summary>
    private const string MarkerFileName = ".made-by-forebears";

    public static void Write(PublishedSite site, string outputPath)
    {
        PrepareEmptyFolder(outputPath);
        CopyFolder(Path.Combine(AppContext.BaseDirectory, "Site", "assets"), Path.Combine(outputPath, "assets"));

        WritePages(site.People, person => person.Link.Page, person => PersonPage.Render(person, site));
        WritePages(site.Families, family => family.Page, family => FamilyPage.Render(family, site));
        WritePages(site.Places, place => place.Page, place => PlacePage.Render(place, site));
        WritePages(site.Sources, source => source.Page, source => SourcePage.Render(source, site));
        WritePages(site.ImagePages, image => new PageLink(image.Image.PagePath, image.Title), image => ImagePage.Render(image, site));

        WritePages(site.Surnames, surname => surname.Page, surname => SurnamePage.Render(surname, site));
        WritePages([PageLayout.SurnameListPath], path => new PageLink(path, ""), _ => SurnameListPage.Render(site));
        WritePages([PageLayout.SearchPath], path => new PageLink(path, ""), _ => SearchPage.Render(site));
        File.WriteAllText(Path.Combine(outputPath, SearchPage.DataPath), SearchData.Create(site));
        File.WriteAllText(Path.Combine(outputPath, PageLayout.HomePath), HomePage.Render(site).ToString());

        WriteImages(site, Directory.CreateDirectory(Path.Combine(outputPath, "media")).FullName);

        void WritePages<TPage>(IEnumerable<TPage> pages, Func<TPage, PageLink> getLink, Func<TPage, Html> render)
        {
            foreach (var page in pages)
            {
                var path = Path.Combine(outputPath, getLink(page).Path);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, render(page).ToString());
            }
        }
    }

    private static void WriteImages(PublishedSite site, string mediaFolder)
    {
        var imagesByFileName = site.ImagePages.ToDictionary(page => page.Image.FileName, page => page.Image);
        try
        {
            // Large scans need a lot of memory, so only a few are worked on at once.
            Parallel.ForEach(site.Images, new ParallelOptions { MaxDegreeOfParallelism = 4 }, WriteImage);
        }
        catch (AggregateException exception) when (exception.InnerExceptions.OfType<UserFacingException>().FirstOrDefault() is { } firstProblem)
        {
            throw firstProblem;
        }

        void WriteImage(ImageToCopy image)
        {
            var cleanImage = ImageCleaner.Clean(File.ReadAllBytes(image.SourcePath))
                ?? throw new UserFacingException($"A photo changed while the site was being built: {image.SourcePath}");
            File.WriteAllBytes(Path.Combine(mediaFolder, image.FileName), cleanImage.Content);

            if (imagesByFileName.TryGetValue(image.FileName, out var published) && published.SmallFileName != published.FileName)
            {
                var smallImage = SmallImageMaker.Make(cleanImage.Content)
                    ?? throw new UserFacingException($"A photo is damaged, so no smaller copy could be made. Replace it or remove it, then build again: {image.SourcePath}");
                File.WriteAllBytes(Path.Combine(mediaFolder, published.SmallFileName), smallImage);
            }
        }
    }

    /// <summary>
    /// Clears the last site first. Otherwise, the page of someone since marked private would stay online.
    /// </summary>
    private static void PrepareEmptyFolder(string outputPath)
    {
        if (Directory.Exists(outputPath) && Directory.EnumerateFileSystemEntries(outputPath).Any())
        {
            if (!File.Exists(Path.Combine(outputPath, MarkerFileName)))
            {
                throw new UserFacingException($"The output folder has other files in it, so it was not cleared: {outputPath}\nChoose an empty or new folder.");
            }

            Directory.Delete(outputPath, recursive: true);
        }

        Directory.CreateDirectory(outputPath);
        File.WriteAllText(Path.Combine(outputPath, MarkerFileName), "This folder is cleared each time the site is built.\n");
    }

    private static void CopyFolder(string sourcePath, string targetPath)
    {
        foreach (var file in Directory.EnumerateFiles(sourcePath, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(targetPath, Path.GetRelativePath(sourcePath, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }
}
