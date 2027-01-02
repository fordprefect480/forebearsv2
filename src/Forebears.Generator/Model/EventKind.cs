namespace Forebears.Generator.Model;

/// <summary>The kinds of event that the site treats in a way of their own.</summary>
public enum EventKind
{
    /// <summary>Any other type, whether Gramps has it built in or a user added it. Only its name says what it is.</summary>
    Other,

    Birth,
    Adoption,
    Baptism,
    Christening,
    Engagement,
    Marriage,
    Divorce,
    Annulment,
    Census,
    Residence,
    Occupation,
    MilitaryService,
    Immigration,
    Death,
    Burial,
    Cremation,
    Will,
    Probate,
}

public static class EventKinds
{
    /// <summary>The names that Gramps gives its own types in an export. They are in English whatever language Gramps is used in.</summary>
    private static readonly Dictionary<string, EventKind> KindsByType = new()
    {
        ["Birth"] = EventKind.Birth,
        ["Adopted"] = EventKind.Adoption,
        ["Baptism"] = EventKind.Baptism,
        ["Christening"] = EventKind.Christening,
        ["Engagement"] = EventKind.Engagement,
        ["Marriage"] = EventKind.Marriage,
        ["Divorce"] = EventKind.Divorce,
        ["Annulment"] = EventKind.Annulment,
        ["Census"] = EventKind.Census,
        ["Residence"] = EventKind.Residence,
        ["Occupation"] = EventKind.Occupation,
        ["Military Service"] = EventKind.MilitaryService,
        ["Immigration"] = EventKind.Immigration,
        ["Death"] = EventKind.Death,
        ["Burial"] = EventKind.Burial,
        ["Cremation"] = EventKind.Cremation,
        ["Will"] = EventKind.Will,
        ["Probate"] = EventKind.Probate,
    };

    public static EventKind Find(string type) => KindsByType.GetValueOrDefault(type, EventKind.Other);
}
