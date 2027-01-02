namespace Forebears.Generator.Model;

public enum ParentRole
{
    Father,
    Mother,
}

/// <summary>What a child is to a parent.</summary>
public enum ParentageKind
{
    Birth,
    Adopted,
    Step,
    Foster,

    /// <summary>Gramps has "Unknown", so the owner does not know whether it was by birth.</summary>
    Unknown,

    /// <summary>"None", "Sponsored" or a relationship that a user added.</summary>
    Other,
}

/// <summary>One child's relationship to one parent. Each parent has a separate link, as the relationships can differ.</summary>
/// <param name="Relationship">
/// The relationship as Gramps names it, such as "Birth", "Stepchild" or a custom value. Use <see cref="Kind"/> to decide anything from it.
/// </param>
public sealed record ParentLink(Person Child, Person Parent, ParentRole Role, string Relationship, string FamilyGrampsId)
{
    public bool IsPrivate { get; init; }

    public ParentageKind Kind { get; } = Relationship switch
    {
        "Birth" => ParentageKind.Birth,
        "Adopted" => ParentageKind.Adopted,
        "Stepchild" => ParentageKind.Step,
        "Foster" => ParentageKind.Foster,
        "Unknown" => ParentageKind.Unknown,
        _ => ParentageKind.Other,
    };

    public bool PassesBranches => Kind is ParentageKind.Birth or ParentageKind.Adopted or ParentageKind.Unknown;

    /// <summary>True for relationships the branch rules do not cover, so the owner should check them.</summary>
    public bool IsUnusual => Kind == ParentageKind.Other;
}
