using Forebears.Generator.Settings;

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
    [InlineData("\"I0005\"", "\"\"", "\"defaultPersonGrampsId\" is missing")]
    public void Explains_mistakes(string original, string replacement, string expectedMessage)
    {
        var exception = Assert.Throws<UserFacingException>(() => SettingsReader.Parse(SampleJson.Replace(original, replacement)));

        Assert.Contains(expectedMessage, exception.Message);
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
