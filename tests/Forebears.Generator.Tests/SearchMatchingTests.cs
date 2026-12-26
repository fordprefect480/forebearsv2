using System.Diagnostics;
using System.Text.Json;

namespace Forebears.Generator.Tests;

/// <summary>Runs the browser's own search code in Node, which must be installed to run these tests.</summary>
public sealed class SearchMatchingTests
{
    private const string Data = """
        {
          "lineNames": ["Ashford Line"],
          "people": [
            { "name": "Anna Ashford", "branches": [1], "page": "1" },
            { "name": "Beatrice Birch", "otherNames": ["Beatrice Ashford", "Trixie"], "branches": [1], "page": "2" },
            { "name": "Joanna Price", "branches": [], "page": "3" },
            { "name": "Łukasz Zieliński", "branches": [], "page": "4" },
            { "name": "Mary O'Brien", "branches": [], "page": "5" },
            { "name": "Mary Ashford", "dates": "1880 to 1950", "branches": [1], "page": "6" },
            { "name": "Mary Ashford", "dates": "1910 to 1990", "branches": [1], "page": "7" }
          ],
          "places": [
            { "name": "Wattle Creek", "within": "New South Wales, Australia", "branches": [1], "page": "8" },
            { "name": "Australia", "branches": [1], "page": "9" }
          ]
        }
        """;

    [Theory]
    [InlineData("ashford", "1 6 7 2")]
    [InlineData("mary ashford", "6 7")]
    [InlineData("Ashford, Mary", "6 7")]
    [InlineData("ann", "1 3")]
    [InlineData("beatrice ashf", "2")]
    [InlineData("trixie birch", "2")]
    [InlineData("zielinski", "4")]
    [InlineData("LUKASZ", "4")]
    [InlineData("obrien", "5")]
    [InlineData("O’Brien", "5")]
    [InlineData("wattle", "8")]
    [InlineData("wattle australia", "8")]
    [InlineData("australia", "9")]
    [InlineData("nobody", "")]
    [InlineData("a", "")]
    [InlineData("  ", "")]
    [InlineData("(.*", "")]
    public void Finds_people_and_places(string typedText, string expectedPages) =>
        Assert.Equal(expectedPages, RunScript($"const found = findMatches(data, {JsonSerializer.Serialize(typedText)}); [...found.people, ...found.places].map(item => item.page).join(' ')"));

    [Theory]
    [InlineData("ashfrod", "1 2 6 7")]
    [InlineData("mery ashfird", "6 7")]
    [InlineData("beatrise", "2")]
    [InlineData("trixy birch", "")]
    [InlineData("trixee", "2")]
    [InlineData("zeilinksi", "4")]
    [InlineData("watle creek", "8")]
    [InlineData("mry", "")]
    [InlineData("mery nobody", "")]
    [InlineData("", "")]
    public void Finds_names_that_are_a_letter_or_two_out(string typedText, string expectedPages) =>
        Assert.Equal(expectedPages, RunScript($"const found = findCloseMatches(data, {JsonSerializer.Serialize(typedText)}); [...found.people, ...found.places].map(item => item.page).join(' ')"));

    [Fact]
    public void Explains_a_close_match_with_another_name() =>
        Assert.Equal("Trixie", RunScript("findMatchingOtherName(data.people[1], 'trixee', true)"));

    [Theory]
    [InlineData("trixie", "Trixie")]
    [InlineData("beatrice ashford", "Beatrice Ashford")]
    [InlineData("beatrice", "null")]
    public void Explains_why_someone_was_found_by_another_name(string typedText, string expectedName) =>
        Assert.Equal(expectedName, RunScript($"String(findMatchingOtherName(data.people[1], {JsonSerializer.Serialize(typedText)}))"));

    private static string RunScript(string expression)
    {
        var matchingCode = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Site", "assets", "scripts", "search-matching.js"));
        var start = new ProcessStartInfo("node", ["-p", $"{matchingCode}\nconst data = {Data};\n{expression}"]) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var node = Process.Start(start)!;
        var output = node.StandardOutput.ReadToEnd().TrimEnd('\n');
        var errors = node.StandardError.ReadToEnd();
        node.WaitForExit();
        Assert.True(node.ExitCode == 0, errors);
        return output;
    }
}
