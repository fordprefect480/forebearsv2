namespace Forebears.Generator.Model;

public enum ParentRole
{
    Father,
    Mother,
}

/// <summary>One child's relationship to one parent. Each parent has a separate link, as the relationships can differ.</summary>
/// <param name="Relationship">The relationship as Gramps names it, such as "Birth", "Stepchild" or a custom value.</param>
public sealed record ParentLink(Person Child, Person Parent, ParentRole Role, string Relationship, string FamilyGrampsId)
{
    public bool IsPrivate { get; init; }

    public bool IsBirth => Relationship == "Birth";

    public bool PassesBranches => Relationship is "Birth" or "Adopted" or "Unknown";

    /// <summary>True for relationships the branch rules do not cover, so the owner should check them.</summary>
    public bool IsUnusual => !PassesBranches && Relationship is not ("Stepchild" or "Foster");
}
