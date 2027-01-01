using System.Text;
using System.Text.Json;
using Forebears.Generator.Gramps;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Tests;

/// <summary>Builds websites and reports from the invented families, always as if on the same day.</summary>
internal static class Samples
{
    public static readonly DateOnly Today = new(2026, 1, 1);

    public static MediaFolder Media => new(RepositoryFiles.Find("samples/media"));

    /// <summary>The invented family with photos, whose website is used for design work.</summary>
    public static ReportData ReadWebsiteFamily() => Read("website-family", Media);

    public static ReportData Read(string name, MediaFolder? mediaFolder = null) => ReportData.Create(
        GrampsXmlReader.ReadFile(RepositoryFiles.Find($"samples/{name}.gramps")),
        SettingsReader.ReadFile(RepositoryFiles.Find($"samples/{name}.settings.json")),
        Today,
        mediaFolder);

    /// <summary>Builds a website from the contents of a small export, in which "I1" must be someone who is not private.</summary>
    public static PublishedSite BuildSite(string xmlContent, MediaFolder? mediaFolder = null)
    {
        var xml = $"""<database xmlns="http://gramps-project.org/xml/1.7.2/">{xmlContent}</database>""";
        var settings = TreeBuilder.Settings with
        {
            Branches = TreeBuilder.Settings.Branches.Select(branch => branch with { StartingPersonGrampsId = "I1" }).ToList(),
            DefaultPersonGrampsId = "I1",
        };
        return ReportData.Create(GrampsXmlReader.Read(new MemoryStream(Encoding.UTF8.GetBytes(xml))), settings, Today, mediaFolder).Site;
    }

    /// <summary>Reads the data back out of a script that the generator writes for the browser.</summary>
    public static JsonElement ReadDataScript(string script) => JsonDocument.Parse(script[(script.IndexOf('=') + 1)..].TrimEnd().TrimEnd(';')).RootElement;

    public static PublishedPerson FindPerson(this PublishedSite site, string grampsId) =>
        site.People.Single(person => person.Link.GrampsId == grampsId);
}
