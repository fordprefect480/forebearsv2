namespace Forebears.Generator.Publishing;

/// <summary>Keeps the owner's own order of events from Gramps, and fits in events from elsewhere by date.</summary>
public static class EventOrder
{
    /// <param name="ordered">Stays in this order, even where its dates go back.</param>
    /// <param name="added">Each goes after any with the same date, or else where the fewest dates around it disagree. Those without a date go last.</param>
    /// <param name="findDate">Returns null if there is no clear date.</param>
    public static List<T> Merge<T, TDate>(IReadOnlyList<T> ordered, IEnumerable<T> added, Func<T, TDate?> findDate)
        where TDate : struct, IComparable<TDate>
    {
        var dates = ordered.Select(findDate).ToList();
        var byPlace = added
            .Select(item => (Item: item, Date: findDate(item)))
            .OrderBy(entry => entry.Date is null)
            .ThenBy(entry => entry.Date)
            .ToLookup(entry => entry.Date is { } date ? FindPlace(dates, date) : ordered.Count, entry => entry.Item);
        return Enumerable.Range(0, ordered.Count + 1)
            .SelectMany(place => byPlace[place].Concat(ordered.Skip(place).Take(1)))
            .ToList();
    }

    /// <summary>Returns how many of the others should come before it.</summary>
    private static int FindPlace<TDate>(List<TDate?> dates, TDate date)
        where TDate : struct, IComparable<TDate>
    {
        var lastWithSameDate = dates.FindLastIndex(other => other?.CompareTo(date) == 0);
        return lastWithSameDate >= 0 ? lastWithSameDate + 1 : Enumerable.Range(0, dates.Count + 1).MinBy(place =>
            dates.Take(place).Count(other => other?.CompareTo(date) > 0) + dates.Skip(place).Count(other => other?.CompareTo(date) < 0));
    }
}
