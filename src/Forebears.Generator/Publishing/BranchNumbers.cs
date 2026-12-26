namespace Forebears.Generator.Publishing;

/// <summary>
/// The branches that someone or something belongs to, as positions in the settings, from 1.
/// Two sets with the same branches are equal, unlike two lists.
/// </summary>
public readonly record struct BranchNumbers
{
    private uint Bits { get; init; }

    public static BranchNumbers Of(IEnumerable<int> numbers) =>
        new() { Bits = numbers.Aggregate(0u, (bits, number) => bits | 1u << number) };

    public static BranchNumbers Combine(IEnumerable<BranchNumbers> sets) =>
        new() { Bits = sets.Aggregate(0u, (bits, set) => bits | set.Bits) };

    public bool Contains(int number) => (Bits & 1u << number) != 0;

    public IReadOnlyList<int> ToList()
    {
        var set = this;
        return Enumerable.Range(1, 31).Where(set.Contains).ToList();
    }

    /// <summary>For example "1 3", which is how pages list them.</summary>
    public override string ToString() => string.Join(" ", ToList());
}
