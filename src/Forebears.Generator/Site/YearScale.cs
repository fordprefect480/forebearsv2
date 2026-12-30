using System.Globalization;

namespace Forebears.Generator.Site;

/// <summary>A row of round years, evenly spaced, with few enough to label on a phone. It never runs past the current year.</summary>
/// <param name="LastYear">A round year, or the current year if that comes first.</param>
public sealed record YearScale(int FirstYear, int Step, int LastYear)
{
    private const int MostSteps = 4;

    private static readonly int[] Steps = [10, 25, 50, 100, 250, 500, 1000, 2500];

    /// <summary>Not a whole number if the scale stops at the current year.</summary>
    public string StepCount => Format((LastYear - FirstYear) / (double)Step);

    /// <summary>The round years, which have a label and a line. The current year has neither, unless it is round.</summary>
    public IEnumerable<int> RoundYears => Enumerable.Range(0, MostSteps + 1)
        .Select(position => FirstYear + (position * Step))
        .Where(year => year <= LastYear);

    /// <param name="years">At least one.</param>
    public static YearScale Covering(IReadOnlyCollection<int> years, int currentYear) => Steps
        .Select(step =>
        {
            var first = years.Min() / step * step;
            var stepCount = Math.Max(1, (years.Max() - first + step - 1) / step);

            // A date after the current year is a mistake in the records, but its bar must still fit.
            var latestEnd = Math.Max(Math.Max(currentYear, years.Max()), first + 1);
            return (StepCount: stepCount, Scale: new YearScale(first, step, Math.Min(first + (stepCount * step), latestEnd)));
        })
        .First(entry => entry.StepCount <= MostSteps)
        .Scale;

    /// <summary>The year's place on the scale, from "0" to "1".</summary>
    public string FindPosition(int year) => Format((year - FirstYear) / (double)(LastYear - FirstYear));

    private static string Format(double number) => number.ToString("0.####", CultureInfo.InvariantCulture);
}
