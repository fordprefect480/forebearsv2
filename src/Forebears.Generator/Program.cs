using Forebears.Generator;
using Forebears.Generator.Gramps;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Settings;
using Forebears.Generator.Site;

try
{
    var options = CommandLineOptions.Parse(args);
    var settings = SettingsReader.ReadFile(options.SettingsPath);
    var tree = GrampsXmlReader.ReadFile(options.InputPath);
    var mediaFolder = options.MediaPath is null ? null : new MediaFolder(options.MediaPath);
    var data = ReportData.Create(tree, settings, DateOnly.FromDateTime(DateTime.Today), mediaFolder);

    var reportPath = Path.GetFullPath(options.ReportPath);
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    File.WriteAllText(reportPath, ReportWriter.WriteReport(data));
    Console.Write(ReportWriter.WriteSummary(data));
    Console.WriteLine($"Full report (private): {reportPath}");

    if (options.SitePath is not null)
    {
        var sitePath = Path.GetFullPath(options.SitePath);
        SiteWriter.Write(data.Site, sitePath);
        Console.WriteLine($"Website: {sitePath} ({data.Site.People.Count} people, {data.Site.Families.Count} families, {data.Site.Places.Count} places, {data.Site.Sources.Count} sources, {data.Site.Images.Count} photos and scans)");
    }

    return 0;
}
catch (UserFacingException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
