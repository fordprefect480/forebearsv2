using Forebears.Generator.Model;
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

        WritePages(site.People, person => person.Link.Page.Path, person => PersonPage.Render(person, site));
        WritePages(site.Families, family => family.Page.Path, family => FamilyPage.Render(family, site));
        WritePages(site.Places, place => place.Page.Path, place => PlacePage.Render(place, site));
        WritePages(site.Sources, source => source.Page.Path, source => SourcePage.Render(source, site));
        WritePages(site.ImagePages, image => image.Image.PagePath, image => ImagePage.Render(image, site));
        WritePages(site.Surnames, surname => surname.Page.Path, surname => SurnamePage.Render(surname, site));

        WriteFile(LineStyles.Path, LineStyles.Create(site));
        WriteFile(PageLayout.SurnameListPath, SurnameListPage.Render(site).ToString());
        WriteFile(PageLayout.SearchPath, SearchPage.Render(site).ToString());
        WriteFile(SearchPage.DataPath, SearchData.Create(site));
        WriteFile(PageLayout.TreePath, TreePage.Render(site).ToString());
        WriteFile(TreePage.DataPath, TreeData.Create(site));
        WriteFile(PageLayout.HomePath, HomePage.Render(site).ToString());

        WriteImages(site, Directory.CreateDirectory(Path.Combine(outputPath, "media")).FullName);

        void WritePages<TPage>(IEnumerable<TPage> pages, Func<TPage, string> getPath, Func<TPage, Html> render)
        {
            foreach (var page in pages)
            {
                WriteFile(getPath(page), render(page).ToString());
            }
        }

        void WriteFile(string relativePath, string content)
        {
            var path = Path.Combine(outputPath, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }
    }

    private static void WriteImages(PublishedSite site, string mediaFolder)
    {
        try
        {
            // Large scans need a lot of memory, so only a few are worked on at once.
            Parallel.ForEach(site.Images, new ParallelOptions { MaxDegreeOfParallelism = 4 }, WriteImage);
        }
        catch (AggregateException exception) when (exception.InnerExceptions.OfType<UserFacingException>().FirstOrDefault() is { } firstProblem)
        {
            throw firstProblem;
        }

        void WriteImage(ImageToCopy imageToCopy)
        {
            var (sourcePath, image) = imageToCopy;
            var cleanImage = ImageCleaner.Clean(File.ReadAllBytes(sourcePath))
                ?? throw new UserFacingException($"A photo changed while the site was being built: {sourcePath}");
            File.WriteAllBytes(Path.Combine(mediaFolder, image.FileName), cleanImage.Content);

            // Portraits are cut from the full size, because a face may be a small part of a group photo.
            foreach (var portrait in imageToCopy.Portraits)
            {
                File.WriteAllBytes(Path.Combine(mediaFolder, portrait.FileName), MakeCopy(cleanImage.Content, portrait.LongestSide, portrait.Crop));
            }

            // Each copy is made from the one before it, because reading a large scan twice is slow.
            var content = cleanImage.Content;
            WriteCopy(image.SmallFileName, SmallImageMaker.SmallSize);
            WriteCopy(image.ThumbnailFileName, SmallImageMaker.ThumbnailSize);

            void WriteCopy(string fileName, int longestSide)
            {
                if (fileName == image.FileName)
                {
                    return;
                }

                content = MakeCopy(content, longestSide);
                File.WriteAllBytes(Path.Combine(mediaFolder, fileName), content);
            }

            byte[] MakeCopy(byte[] original, int longestSide, PhotoCrop? crop = null) => SmallImageMaker.Make(original, longestSide, crop)
                ?? throw new UserFacingException($"A photo is damaged, so no smaller copy could be made. Replace it or remove it, then build again: {sourcePath}");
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
