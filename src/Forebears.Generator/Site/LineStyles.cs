using Forebears.Generator.Publishing;
using Forebears.Generator.Settings;

namespace Forebears.Generator.Site;

/// <summary>The styles that give each family line its colour. They are written for each site, because the settings choose the colours.</summary>
public static class LineStyles
{
    public const string Path = "assets/lines.css";

    public static string Create(PublishedSite site) => string.Concat(site.Lines.Select(line =>
    {
        var (full, tab, person, desk) = Find(line.Colour);
        return $$"""
            .line-{{line.Number}} { --line: {{full}}; --tab-tint: {{tab}}; --person-tint: {{person}}; --desk-tint: {{desk}}; }
            html[data-side="{{line.Number}}"], html[data-side="{{line.Number}}"] body { --desk-tint: {{desk}}; }

            """;
    }));

    /// <summary>White text on the full colour, and the full colour on white, have a contrast of at least 6.5:1.</summary>
    private static (string Full, string TabTint, string PersonTint, string DeskTint) Find(LineColour colour) => colour switch
    {
        LineColour.Red => ("#a82f1c", "#e3bcb6", "#fbd4cc", "#e8dfe0"),
        LineColour.Blue => ("#1d4f91", "#b7c7dc", "#cbe0fc", "#dbe2ea"),
        LineColour.Green => ("#1f6846", "#b7cfc4", "#c6e8d3", "#dbe4e3"),
        LineColour.Purple => ("#6b3a86", "#d0c0d8", "#e8d6f4", "#e2e0e9"),
        _ => throw new ArgumentOutOfRangeException(nameof(colour)),
    };
}
