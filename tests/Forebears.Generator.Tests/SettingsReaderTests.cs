using Forebears.Generator.Settings;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

public class SettingsReaderTests
{
    private static readonly string SampleJson = File.ReadAllText(RepositoryFiles.Find("settings.sample.json"));

    [Fact]
    public void Reads_the_sample_settings()
    {
        var settings = SettingsReader.Parse(SampleJson);

        Assert.Equal(4, settings.Branches.Count);
        Assert.Equal(["TAG 1"], settings.Branches[0].GrampsTags);
        Assert.Equal(110, settings.AssumeLivingIfBornWithinYears);
    }

    [Theory]
    [InlineData("\"TAG 2\"", "\"TAG 1\"", "used by more than one branch")]
    [InlineData("\"defaultPersonGrampsId\"", "\"defaultPersonGrampsID\"", "could not be read")]
    [InlineData("110", "0", "between 1 and 200")]
    [InlineData("me@example.com", "nobody", "must be an email address")]
    [InlineData("[\"TAG 1\"]", "[]", "at least one name")]
    [InlineData("[\"TAG 1\"]", "null", "at least one name")]
    [InlineData("[\"TAG 1\"]", "[\"TAG 1\"], \"colour\": \"pink\"", "Choose from \"red\", \"blue\", \"green\", \"purple\"")]
    [InlineData("\"displayName\"", "\"colour\": \"red\", \"displayName\"", "More than one branch has the colour \"red\"")]
    [InlineData("\"I0005\"", "\"\"", "\"defaultPersonGrampsId\" is missing")]
    public void Explains_mistakes(string original, string replacement, string expectedMessage)
    {
        var exception = Assert.Throws<UserFacingException>(() => SettingsReader.Parse(SampleJson.Replace(original, replacement)));

        Assert.Contains(expectedMessage, exception.Message);
    }

    [Fact]
    public void Lines_have_the_colours_they_ask_for_and_share_out_the_rest()
    {
        Assert.Equal([LineColour.Red, LineColour.Blue, LineColour.Green, LineColour.Purple], LineColours.Assign(SettingsReader.Parse(SampleJson).Branches));

        var json = SampleJson.Replace("[\"TAG 1\"]", "[\"TAG 1\"], \"colour\": \"Purple\"").Replace("[\"TAG 3\"]", "[\"TAG 3\"], \"colour\": \"red\"");
        Assert.Equal([LineColour.Purple, LineColour.Blue, LineColour.Red, LineColour.Green], LineColours.Assign(SettingsReader.Parse(json).Branches));
    }

    [Fact]
    public void Each_line_s_styles_use_its_own_colour()
    {
        var site = Samples.ReadWebsiteFamily().Site;
        var styles = LineStyles.Create(site with { Lines = [site.Lines[0] with { Colour = LineColour.Purple }, site.Lines[1] with { Colour = LineColour.Red }] });

        Assert.Contains(".line-1 { --line: #6b3a86;", styles);
        Assert.Contains(".line-2 { --line: #a82f1c;", styles);
    }

    [Fact]
    public void Stops_when_a_named_person_is_not_in_the_export()
    {
        var tree = new TreeBuilder();
        tree.AddPerson("I0001");

        var exception = Assert.Throws<UserFacingException>(() => SettingsReader.CheckPeopleExist(SettingsReader.Parse(SampleJson), tree.Build()));

        Assert.DoesNotContain("I0001", exception.Message);
        Assert.Contains("I0002", exception.Message);
        Assert.Contains("I0005", exception.Message);
    }
}
