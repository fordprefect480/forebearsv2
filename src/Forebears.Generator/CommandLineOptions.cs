namespace Forebears.Generator;

/// <param name="MediaPath">The folder of photos and scans. Null when only a report is wanted.</param>
/// <param name="SitePath">Where to write the website. Null when only a report is wanted.</param>
public sealed record CommandLineOptions(string InputPath, string SettingsPath, string ReportPath, string? MediaPath, string? SitePath)
{
    public const string Usage = """
        Usage:
          report --input <export.gramps> --settings <settings.json> [--report <report.md>]
          build  --input <export.gramps> --settings <settings.json> --media <folder> [--site <folder>] [--report <report.md>]
        """;

    public static CommandLineOptions Parse(string[] arguments)
    {
        if (arguments.Length % 2 == 0 || arguments[0] is not ("report" or "build"))
        {
            throw new UserFacingException(Usage);
        }

        var isBuild = arguments[0] == "build";
        string[] allowedOptions = isBuild
            ? ["--input", "--settings", "--report", "--media", "--site"]
            : ["--input", "--settings", "--report"];
        var values = new Dictionary<string, string>();
        foreach (var pair in arguments.Skip(1).Chunk(2))
        {
            if (!allowedOptions.Contains(pair[0]) || !values.TryAdd(pair[0], pair[1]))
            {
                throw new UserFacingException($"Unknown or repeated option: {pair[0]}\n{Usage}");
            }
        }

        string[] requiredOptions = isBuild ? ["--input", "--settings", "--media"] : ["--input", "--settings"];
        if (requiredOptions.Any(option => !values.ContainsKey(option)))
        {
            throw new UserFacingException(Usage);
        }

        var reportPath = values.GetValueOrDefault("--report", Path.Combine("private", "report.md"));
        if (!string.Equals(Path.GetExtension(reportPath), ".md", StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFacingException("The report's file name must end in .md, so it cannot overwrite your export or settings.");
        }

        var sitePath = isBuild ? values.GetValueOrDefault("--site", "site") : null;
        if (sitePath is not null && IsInside(reportPath, sitePath))
        {
            throw new UserFacingException("The report is private, so it cannot be saved inside the website's folder.");
        }

        return new CommandLineOptions(values["--input"], values["--settings"], reportPath, values.GetValueOrDefault("--media"), sitePath);
    }

    private static bool IsInside(string path, string folder)
    {
        var relativePath = Path.GetRelativePath(Path.GetFullPath(folder), Path.GetFullPath(path));
        return !Path.IsPathRooted(relativePath) && relativePath.Split(Path.DirectorySeparatorChar)[0] != "..";
    }
}
