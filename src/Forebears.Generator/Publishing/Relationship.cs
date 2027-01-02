namespace Forebears.Generator.Publishing;

public enum RelationshipKind
{
    Adoption,
    Step,
    Foster,

    /// <summary>A child who is, for example, the stepchild of only one of a couple.</summary>
    DiffersByParent,

    /// <summary>Someone who grew up in the same family but shares no parents.</summary>
    SameHome,
}

/// <summary>How a relative is related, if it is not by birth.</summary>
/// <param name="Kind">Use this to decide anything, because the words are only for readers.</param>
public sealed record Relationship(RelationshipKind Kind, string Words)
{
    public static readonly Relationship SameHome = new(RelationshipKind.SameHome, "grew up in the same family");

    private static readonly Relationship Adopted = new(RelationshipKind.Adoption, "adopted");
    private static readonly Relationship AdoptiveParent = new(RelationshipKind.Adoption, "adoptive parent");
    private static readonly Relationship Stepchild = new(RelationshipKind.Step, "stepchild");
    private static readonly Relationship Stepparent = new(RelationshipKind.Step, "stepparent");
    private static readonly Relationship FosterChild = new(RelationshipKind.Foster, "foster child");
    private static readonly Relationship FosterParent = new(RelationshipKind.Foster, "foster parent");

    /// <summary>Whether a reader could tell from it that someone was adopted.</summary>
    public bool RevealsAdoption { get; private init; } = Kind == RelationshipKind.Adoption;

    /// <summary>For where there is little room, such as "stepchild" for "stepchild of Frank Ashford".</summary>
    public string ShortWords { get; private init; } = Words;

    public static Relationship OfChild(RelationshipKind kind) => Choose(kind, Adopted, Stepchild, FosterChild);

    public static Relationship OfParent(RelationshipKind kind) => Choose(kind, AdoptiveParent, Stepparent, FosterParent);

    /// <param name="differences">What the child is to each parent, such as the stepchild of "Frank Ashford". Parents by birth are left out.</param>
    public static Relationship OfChildToEach(IReadOnlyCollection<(Relationship Relationship, string ParentName)> differences) =>
        new(RelationshipKind.DiffersByParent, string.Join(", ", differences.Select(difference => $"{difference.Relationship.Words} of {difference.ParentName}")))
        {
            ShortWords = differences.First().Relationship.Words,
            RevealsAdoption = differences.Any(difference => difference.Relationship.RevealsAdoption),
        };

    private static Relationship Choose(RelationshipKind kind, Relationship adoption, Relationship step, Relationship foster) => kind switch
    {
        RelationshipKind.Adoption => adoption,
        RelationshipKind.Step => step,
        RelationshipKind.Foster => foster,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind is not between a parent and child."),
    };
}
