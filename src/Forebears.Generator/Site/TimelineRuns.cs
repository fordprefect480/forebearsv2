using System.Globalization;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Site;

/// <summary>Events in a row that a timeline groups under one heading.</summary>
/// <param name="FirstRow">Its first event's place among the dated events.</param>
public sealed record TimelineRun(int FirstRow, IReadOnlyList<PublishedEvent> Events)
{
    public int LastRow => FirstRow + Events.Count - 1;
}

/// <summary>
/// Finds military events in a row, so that a service record reads as one chapter of a life. Anything else that happened
/// meanwhile, such as a marriage, stays in its place on the timeline and splits them.
/// </summary>
public static class TimelineRuns
{
    private const string GroupedType = "Military Service";

    /// <summary>Fewer than this are clear without a heading.</summary>
    private const int Fewest = 4;

    public static IReadOnlyList<TimelineRun> Find(IReadOnlyList<PublishedEvent> events)
    {
        var runs = new List<TimelineRun>();
        for (var row = 0; row < events.Count; row++)
        {
            var run = events.Skip(row).TakeWhile(lifeEvent => lifeEvent is { Title: GroupedType, IsAfterDeath: false }).ToList();
            if (run.Count >= Fewest)
            {
                runs.Add(new TimelineRun(row, run));
            }

            row += run.Count;
        }

        return runs;
    }

    /// <summary>Such as "1939 to 1941". Null if it all began and ended in the year beside its first event.</summary>
    public static string? DescribeYears(TimelineRun run)
    {
        var first = run.Events.Min(lifeEvent => lifeEvent.Year!.Value);
        var last = run.Events.Max(FindLastYear);
        return last == first ? null : string.Create(CultureInfo.InvariantCulture, $"{first} to {last}");
    }

    /// <summary>The end of a period counts only if its year is clear.</summary>
    private static int FindLastYear(PublishedEvent lifeEvent) =>
        lifeEvent.End is { } end && end.First.Year == end.Last.Year ? Math.Max(end.Last.Year, lifeEvent.Year!.Value) : lifeEvent.Year!.Value;

    /// <summary>The bars that pass the heading, from before the run. Its events have their own pieces.</summary>
    /// <param name="bars">The pieces beside each dated event, up to the person's death.</param>
    public static IReadOnlyList<BarPiece> FindBarsFromBefore(TimelineRun run, IReadOnlyList<IReadOnlyList<BarPiece>> bars) =>
        bars[run.FirstRow].Where(piece => piece.Part != BarPart.Start).Select(piece => piece with { Part = BarPart.Middle }).ToList();
}
