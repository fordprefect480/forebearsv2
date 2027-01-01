namespace Forebears.Generator.Settings;

/// <summary>The colours a family line can have, in the order they are given to branches that do not ask for one.</summary>
public enum LineColour
{
    Red,
    Blue,
    Green,
    Purple,
}

public static class LineColours
{
    public static string Names { get; } = string.Join(", ", Enum.GetNames<LineColour>().Select(name => $"\"{name.ToLowerInvariant()}\""));

    /// <summary>Null if there is no such colour.</summary>
    public static LineColour? Find(string? name) =>
        Enum.GetValues<LineColour>().Cast<LineColour?>().FirstOrDefault(colour => string.Equals(colour.ToString(), name, StringComparison.OrdinalIgnoreCase));

    /// <summary>One colour for each branch, in the same order. Branches that ask for one come first, and the others share out the rest.</summary>
    public static IReadOnlyList<LineColour> Assign(IReadOnlyList<BranchSettings> branches)
    {
        var chosen = branches.Select(branch => Find(branch.Colour)).ToList();
        var spare = new Queue<LineColour>(Enum.GetValues<LineColour>().Where(colour => !chosen.Contains(colour)));
        return chosen.Select(colour => colour ?? spare.Dequeue()).ToList();
    }
}
