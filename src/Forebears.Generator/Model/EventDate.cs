namespace Forebears.Generator.Model;

/// <summary>The outer limits of a recorded date. A null limit means the record does not give one.</summary>
/// <param name="Text">The date in words, for reports.</param>
/// <param name="Problem">Why the date could not be used, or null if it was understood.</param>
public sealed record EventDate(string Text, DateOnly? Earliest, DateOnly? Latest, string? Problem = null);
