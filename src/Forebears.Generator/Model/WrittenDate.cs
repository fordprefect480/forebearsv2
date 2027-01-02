using System.Globalization;

namespace Forebears.Generator.Model;

public enum DateForm
{
    /// <summary>A single date, or one year or month that it was in.</summary>
    On,

    About,
    Before,
    After,
    From,
    To,

    /// <summary>One date somewhere between two others.</summary>
    Between,

    /// <summary>Something that lasted from one date to another.</summary>
    Period,
}

public enum DateQuality
{
    Recorded,

    /// <summary>Someone guessed it.</summary>
    Estimated,

    /// <summary>Someone worked it out, such as from an age.</summary>
    Calculated,
}

/// <summary>A day, month or year as the record has it, in the calendar it was written in. Each part is null if it is not known.</summary>
public readonly record struct WrittenDay(int? Year, int? Month, int? Day);

/// <summary>
/// The parts of a date as recorded, so that nothing has to be worked out from its words. <see cref="DateWords"/> puts it into words,
/// and <see cref="EventDate"/> has the days that it could mean.
/// </summary>
/// <param name="Last">The end of a <see cref="DateForm.Between"/> or <see cref="DateForm.Period"/>. Null for any other form.</param>
public sealed record WrittenDate(DateForm Form, WrittenDay First, WrittenDay? Last, DateQuality Quality)
{
    /// <summary>A year with fewer digits is more likely to be a typing mistake.</summary>
    private const int EarliestLikelyYear = 100;

    /// <summary>Readers need to know that a date is not certain, but not whether someone guessed it or worked it out.</summary>
    public bool IsEstimated => Quality != DateQuality.Recorded;

    public bool HasYears => First.Year is not null && (Last is null || Last.Value.Year is not null);

    public bool HasOnlyYears => this == WithYearsOnly();

    /// <summary>Whether it is no more and no less than a year, such as "1927".</summary>
    public bool IsPlainYear => Form == DateForm.On && !IsEstimated && First is { Year: not null, Month: null };

    /// <summary>Null for an estimate, or anything less simple than a date or "about" one.</summary>
    public SingleYear? SingleYear => !IsEstimated && (Form is DateForm.On or DateForm.About) && First.Year is >= EarliestLikelyYear and var year ? new SingleYear(year, Form == DateForm.About) : null;

    public WrittenDate WithYearsOnly() => this with
    {
        First = new WrittenDay(First.Year, null, null),
        Last = Last is { } last ? new WrittenDay(last.Year, null, null) : null,
    };
}

/// <summary>The year of a date that is simple enough to go after "in".</summary>
public readonly record struct SingleYear(int Year, bool IsAbout)
{
    /// <summary>Such as "1927" or "about 1927".</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{(IsAbout ? "about " : "")}{Year}");
}
