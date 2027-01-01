using System.Globalization;
using System.Text.RegularExpressions;

namespace Forebears.Generator.Model;

/// <summary>Where a place is on a map, in degrees. South and west are negative.</summary>
public sealed partial record Coordinates(double Latitude, double Longitude)
{
    /// <summary>
    /// Reads what was typed in Gramps, such as "-33.28" or "50° 52′ 21.9″ N". Null if either half is missing or unclear,
    /// because no pin is better than one in the wrong place.
    /// </summary>
    public static Coordinates? Read(string? latitude, string? longitude) =>
        ReadDegrees(latitude, "NS", 90) is { } north && ReadDegrees(longitude, "EW", 180) is { } east
            ? new Coordinates(north, east)
            : null;

    private static double? ReadDegrees(string? text, string directions, double largest)
    {
        var match = Degrees().Match((text ?? "").Trim().Replace(',', '.').ToUpperInvariant());
        var direction = match.Groups["before"].Value + match.Groups["after"].Value;
        if (!match.Success || direction.Length > 1 || (direction.Length == 1 && !directions.Contains(direction)))
        {
            return null;
        }

        var (minutes, seconds) = (ReadNumber("minutes"), ReadNumber("seconds"));
        var size = ReadNumber("degrees") + (minutes / 60) + (seconds / 3600);
        if (minutes >= 60 || seconds >= 60 || size > largest)
        {
            return null;
        }

        return match.Groups["minus"].Success || direction is "S" or "W" ? -size : size;

        double ReadNumber(string name) =>
            match.Groups[name] is { Success: true } group ? double.Parse(group.Value, CultureInfo.InvariantCulture) : 0;
    }

    [GeneratedRegex("""^(?<before>[NSEW]?)\s*(?<minus>-)?\s*(?<degrees>\d+(\.\d+)?)\s*[°:]?\s*((?<minutes>\d+(\.\d+)?)\s*['′’:]?\s*((?<seconds>\d+(\.\d+)?)\s*("|″|”|'')?\s*)?)?(?<after>[NSEW]?)$""", RegexOptions.CultureInvariant)]
    private static partial Regex Degrees();
}
