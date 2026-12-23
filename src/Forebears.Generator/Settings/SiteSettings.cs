namespace Forebears.Generator.Settings;

public sealed record SiteSettings
{
    public required IReadOnlyList<BranchSettings> Branches { get; init; }

    public required string DefaultPersonGrampsId { get; init; }

    public required int AssumeLivingIfBornWithinYears { get; init; }

    public required string CorrectionsEmailAddress { get; init; }
}

public sealed record BranchSettings
{
    public required string DisplayName { get; init; }

    public required IReadOnlyList<string> GrampsTags { get; init; }

    public required string StartingPersonGrampsId { get; init; }
}
