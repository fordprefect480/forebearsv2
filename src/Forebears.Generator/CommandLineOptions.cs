namespace Forebears.Generator;

public sealed record CommandLineOptions(string InputPath, string SettingsPath, string OutputPath)
{
    public const string Usage = "Usage: report --input <export.gramps> --settings <settings.json> [--output <report.md>]";

    private static readonly string DefaultOutputPath = Path.Combine("private", "report.md");

    public static CommandLineOptions Parse(string[] arguments)
    {
        if (arguments.Length % 2 == 0 || arguments[0] != "report")
        {
            throw new UserFacingException(Usage);
        }

        var values = new Dictionary<string, string>();
        foreach (var pair in arguments.Skip(1).Chunk(2))
        {
            if (pair[0] is not ("--input" or "--settings" or "--output") || !values.TryAdd(pair[0], pair[1]))
            {
                throw new UserFacingException($"Unknown or repeated option: {pair[0]}\n{Usage}");
            }
        }

        if (!values.TryGetValue("--input", out var inputPath) || !values.TryGetValue("--settings", out var settingsPath))
        {
            throw new UserFacingException(Usage);
        }

        var outputPath = values.GetValueOrDefault("--output", DefaultOutputPath);
        if (!string.Equals(Path.GetExtension(outputPath), ".md", StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFacingException("The report's file name must end in .md, so it cannot overwrite your export or settings.");
        }

        return new CommandLineOptions(inputPath, settingsPath, outputPath);
    }
}
