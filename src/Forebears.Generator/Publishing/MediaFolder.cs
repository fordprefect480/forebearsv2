using Forebears.Generator.Model;

namespace Forebears.Generator.Publishing;

/// <summary>Finds the owner's photos and scans on this computer.</summary>
public sealed class MediaFolder
{
    private readonly string rootPath;

    public MediaFolder(string path)
    {
        rootPath = Path.GetFullPath(path);
        if (!Directory.Exists(rootPath))
        {
            throw new UserFacingException($"The media folder was not found: {path}");
        }
    }

    /// <summary>
    /// Gramps may record a full path from another computer. Trying ever shorter endings of the path finds the
    /// file wherever the media folder now is. Files outside the media folder are never used.
    /// </summary>
    public string? FindFile(MediaItem media)
    {
        var segments = media.Path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        if (segments.Contains(".."))
        {
            return null;
        }

        return Enumerable.Range(0, segments.Length)
            .Select(start => Path.Combine([rootPath, .. segments[start..]]))
            .FirstOrDefault(File.Exists);
    }
}
