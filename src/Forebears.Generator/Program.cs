using Forebears.Generator;
using Forebears.Generator.Gramps;
using Forebears.Generator.Reporting;
using Forebears.Generator.Settings;

try
{
    var options = CommandLineOptions.Parse(args);
    var settings = SettingsReader.ReadFile(options.SettingsPath);
    var tree = GrampsXmlReader.ReadFile(options.InputPath);
    var data = ReportData.Create(tree, settings, DateOnly.FromDateTime(DateTime.Today));

    var outputPath = Path.GetFullPath(options.OutputPath);
    Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
    File.WriteAllText(outputPath, ReportWriter.WriteReport(data));

    Console.Write(ReportWriter.WriteSummary(data));
    Console.WriteLine($"Full report (private): {outputPath}");
    return 0;
}
catch (UserFacingException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
