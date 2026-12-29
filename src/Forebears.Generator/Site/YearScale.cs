using System.Globalization;

namespace Forebears.Generator.Site;

/// <summary>A row of round years, evenly spaced, with few enough to label on a phone.</summary>
public sealed record YearScale(int FirstYear, int Step, int StepCount)
{
    private const int MostSteps = 4;

    private static readonly int[] Steps = [10, 25, 50, 100, 250, 500, 1000, 2500];

    public IEnumerable<int> Years => Enumerable.Range(0, StepCount + 1).Select(position => FirstYear + (position * Step));

    /// <param name="years">At least one.</param>
    public static YearScale Covering(IReadOnlyCollection<int> years) => Steps
        .Select(step =>
        {
            var first = years.Min() / step * step;
            return new YearScale(first, step, Math.Max(1, (years.Max() - first + step - 1) / step));
        })
        .First(scale => scale.StepCount <= MostSteps);

    /// <summary>The year's place on the scale, from "0" to "1".</summary>
    public string FindPosition(int year) =>
        ((year - FirstYear) / (double)(Step * StepCount)).ToString("0.####", CultureInfo.InvariantCulture);
}
