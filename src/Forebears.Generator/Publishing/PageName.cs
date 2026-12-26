using System.Text;

namespace Forebears.Generator.Publishing;

/// <summary>Turns Gramps IDs into page paths.</summary>
public static class PageName
{
    public static string ForPerson(string grampsId) => $"people/{MakeSafe(grampsId)}.html";

    public static string ForFamily(string grampsId) => $"families/{MakeSafe(grampsId)}.html";

    public static string ForPlace(string grampsId) => $"places/{MakeSafe(grampsId)}.html";

    public static string ForSource(string grampsId) => $"sources/{MakeSafe(grampsId)}.html";

    /// <summary>Unusual characters become codes, so two IDs can never share a file name.</summary>
    public static string MakeSafe(string grampsId)
    {
        var safeName = new StringBuilder();
        foreach (var character in grampsId)
        {
            safeName.Append(char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) ? character : $"-{(int)character:x}-");
        }

        return safeName.ToString();
    }
}
