namespace Forebears.Generator.Rules;

public enum LivingStatusReason
{
    // Deceased
    DeathRecord,
    BornTooLongAgo,
    EstimatedBornTooLongAgo,

    // Living
    BornRecently,
    EstimatedBornRecently,
    ConflictingEvidence,
    NotEnoughEvidence,
}

/// <param name="Explanation">The evidence in words, for the owner's report.</param>
/// <param name="ReliesOnPrivateRecord">True if the person would not count as deceased without a private record.</param>
/// <param name="ReliesOnProbate">True if a probate record is the only record of the person's death.</param>
public sealed record LivingStatus(
    LivingStatusReason Reason,
    string Explanation,
    bool ReliesOnPrivateRecord = false,
    bool ReliesOnProbate = false)
{
    public bool IsLiving => Reason is not (
        LivingStatusReason.DeathRecord or LivingStatusReason.BornTooLongAgo or LivingStatusReason.EstimatedBornTooLongAgo);
}
