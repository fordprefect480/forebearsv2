using Forebears.Generator.Model;

namespace Forebears.Generator.Gramps;

/// <summary>A place with every name and larger place it has had, and when, in the order Gramps lists them.</summary>
internal sealed class DatedPlace(Place latest, IReadOnlyList<(string Value, EventDate? Date)> names, IReadOnlyList<(string Handle, EventDate? Date)> enclosures)
{
    public Place Latest => latest;

    public IReadOnlyList<(string Value, EventDate? Date)> Names => names;

    public IReadOnlyList<(string Handle, EventDate? Date)> Enclosures => enclosures;

    /// <summary>
    /// The first that fits the day, as Gramps does. Gramps takes a year such as "1941" to mean only 1 January, and shows nothing if
    /// none fits. Here a year covers every day in it, and the first is used if none fits.
    /// </summary>
    /// <param name="choices">At least one.</param>
    /// <param name="day">Null for the most recent.</param>
    public static string Choose(IReadOnlyList<(string Value, EventDate? Date)> choices, DateOnly? day)
    {
        var target = day ?? DateOnly.MaxValue;
        return choices.Where(choice => Covers(choice.Date, target)).Append(choices[0]).First().Value;
    }

    private static bool Covers(EventDate? date, DateOnly day) =>
        date is null || (date.Problem is null && (date.Earliest is null || date.Earliest <= day) && (date.Latest is null || date.Latest >= day));
}
