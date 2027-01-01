namespace Forebears.Generator.Settings;

public sealed record SiteSettings
{
    /// <summary>The name shown in the header and browser tab.</summary>
    public string SiteName { get; init; } = "Family tree";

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

    /// <summary>Such as "purple". Null to use the next colour that no other branch asks for.</summary>
    public string? Colour { get; init; }
}
