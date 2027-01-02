using Forebears.Generator.Publishing;
using Forebears.Generator.Settings;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>Words and numbers that the generator, the browser's code and the styles must agree on, although no compiler checks them.</summary>
public sealed class SharedWordsTests
{
    [Theory]
    [InlineData(RelationshipKind.Step, "true")]
    [InlineData(RelationshipKind.Foster, "true")]
    [InlineData(RelationshipKind.Adoption, "false")]
    public void The_tree_knows_step_and_foster_parents_by_the_same_names(RelationshipKind kind, string expected) =>
        Assert.Equal(expected, BrowserScript.Run(["relationship.js"], $"String(isStepOrFoster({{ id: 'I1', kind: '{TreeData.NameKind(kind)}' }}))"));

    [Fact]
    public void The_tree_uses_the_same_name_for_adoption_and_words_for_missing_dates()
    {
        Assert.Contains($"\"{TreeData.NameKind(RelationshipKind.Adoption)}\"", ReadAsset("scripts/tree-view.js"));
        Assert.Contains($"\"{PublishedSite.DatesNotKnown}\"", ReadAsset("scripts/tree.js"));
    }

    [Fact]
    public void Every_side_a_site_can_have_has_styles()
    {
        var styles = ReadAsset("site.css");
        Assert.All(Enumerable.Range(1, LineColours.Count), number =>
        {
            Assert.Contains($"html[data-side=\"{number}\"] .for-side:not([data-for~=\"{number}\"])", styles);
            Assert.Contains($"[data-branches]:not([data-branches~=\"{number}\"])", styles);
            Assert.Contains($".people-list .line-label.line-{number}", styles);
        });
    }

    private static string ReadAsset(string path) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Site", "assets", path));
}
