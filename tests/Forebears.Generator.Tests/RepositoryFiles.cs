namespace Forebears.Generator.Tests;

internal static class RepositoryFiles
{
    /// <summary>Finds a file by its path from the top of the repository.</summary>
    public static string Find(string relativePath)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Forebears.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder?.FullName ?? throw new InvalidOperationException("The repository was not found."), relativePath);
    }
}
