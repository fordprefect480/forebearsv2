using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

public enum BarPart
{
    /// <summary>The bar begins beside its own event.</summary>
    Start,

    Middle,

    /// <summary>The bar ends after this event, which happened during the period.</summary>
    End,

    /// <summary>The bar ends level with this event, which happened in the year that the period ended, or was a death.</summary>
    EndAtEvent,
}

/// <param name="Lane">1 is beside the timeline and 2 is further out.</param>
public sealed record BarPiece(int Lane, BarPart Part);

/// <summary>
/// Finds the periods that other events happened during, and gives each one a bar beside the timeline.
/// Estimated periods count as written, because the page says that they are estimated.
/// Periods with nothing during them get no bar here.
/// </summary>
public static class TimelineBars
{
    private const int LaneCount = 2;

    /// <summary>Allows a date that gives only its year, but not one such as "between 1920 and 1950".</summary>
    private const int LongestClearRangeInDays = 366;

    /// <param name="events">Dated events in the order shown, up to the person's death.</param>
    /// <returns>For each event, the pieces of bar beside it.</returns>
    public static IReadOnlyList<IReadOnlyList<BarPiece>> Arrange(IReadOnlyList<PublishedEvent> events)
    {
        var bars = new List<Bar>();
        for (var index = 0; index < events.Count; index++)
        {
            if (FindBar(events, index) is { } bar && bars.Count(other => other.LastRow >= bar.FirstRow) < LaneCount)
            {
                bars.Add(bar);
            }
        }

        var lanes = new Dictionary<Bar, int>();
        foreach (var bar in bars)
        {
            // The earlier of two overlapping bars goes further out, so the later one can join the timeline directly.
            var takenLane = bars.TakeWhile(other => other != bar).Where(other => other.LastRow >= bar.FirstRow).Select(other => lanes[other]).FirstOrDefault();
            var hasLaterOverlap = bars.SkipWhile(other => other != bar).Skip(1).Any(other => other.FirstRow <= bar.LastRow);
            lanes[bar] = takenLane != 0 ? LaneCount + 1 - takenLane : hasLaterOverlap ? 2 : 1;
        }

        return events.Select((_, row) => (IReadOnlyList<BarPiece>)bars
            .Where(bar => bar.FirstRow <= row && row <= bar.LastRow)
            .Select(bar => new BarPiece(lanes[bar], row == bar.FirstRow ? BarPart.Start : row < bar.LastRow ? BarPart.Middle : bar.LastPart))
            .ToList()).ToList();
    }

    private static Bar? FindBar(IReadOnlyList<PublishedEvent> events, int firstRow)
    {
        if (events[firstRow] is not { IsPeriod: true, End: { } end })
        {
            return null;
        }

        // The owner's order can go back in time, and an event from before the period did not happen during it.
        var start = FindDays(events[firstRow]).First;
        var lastRow = firstRow;
        while (lastRow + 1 < events.Count && FindDays(events[lastRow + 1]).Last >= start && FindDays(events[lastRow + 1]).Last < end.First)
        {
            lastRow++;
        }

        if (lastRow == firstRow)
        {
            return null;
        }

        // An event in the same year as the end may have marked it, such as a retirement. A new period starts its own bar.
        var next = lastRow + 1 < events.Count ? events[lastRow + 1] : null;
        return next is { IsPeriod: false } && FindDays(next).Last >= start && FindDays(next).First <= end.Last
            ? new Bar(firstRow, lastRow + 1, BarPart.EndAtEvent)
            : new Bar(firstRow, lastRow, events[lastRow].IsDeath ? BarPart.EndAtEvent : BarPart.End);
    }

    private static bool IsClear(DayRange range) => range.Last.DayNumber - range.First.DayNumber <= LongestClearRangeInDays;

    /// <summary>An approximate event counts as being in its recorded year, which is also how the timeline is ordered.</summary>
    private static DayRange FindDays(PublishedEvent lifeEvent) =>
        lifeEvent.Start is { } start && IsClear(start)
            ? start
            : new DayRange(new DateOnly(lifeEvent.Year!.Value, 1, 1), new DateOnly(lifeEvent.Year.Value, 12, 31));

    private sealed record Bar(int FirstRow, int LastRow, BarPart LastPart);
}
