using System.Xml.Linq;
using Forebears.Generator.Gramps;
using Forebears.Generator.Model;
using Forebears.Generator.Publishing;

namespace Forebears.Generator.Tests;

/// <summary>Checks how dates are worded. Everything is worked out from their parts, so each form of date needs checking only here.</summary>
public sealed class LifeDatesTests
{
    [Theory]
    [InlineData("25 November 1840", "16 April 1900", "25 November 1840 – 16 April 1900", "1840–1900", "1840–1900")]
    [InlineData("about May 1907", "1975", "About May 1907 – 1975", "About 1907 – 1975", "c. 1907 – 1975")]
    [InlineData("before 1850", "about 1900", "Before 1850 – about 1900", "Before 1850 – about 1900", "Before 1850 – c. 1900")]
    [InlineData("1850", "2 June 1900 (est.)", "Born 1850, died 2 June 1900 (est.)", "Born 1850, died 1900 (est.)", "1850 – c. 1900")]
    [InlineData("about 1850", "1900 (est.)", "Born about 1850, died 1900 (est.)", "Born about 1850, died 1900 (est.)", "c. 1850 – c. 1900")]
    [InlineData("1850 (est.)", "before 1900 (est.)", "Born 1850 (est.), died before 1900 (est.)", "Born 1850 (est.), died before 1900 (est.)", "c. 1850 – before 1900")]
    [InlineData("between 1892 and 1896 (est.)", "1960", "Born 1892 to 1896 (est.), died 1960", "Born 1892 to 1896 (est.), died 1960", "1892–1896 to 1960")]
    [InlineData("between 3 May 1900 and 5 May 1900", null, "Born 3 May 1900 to 5 May 1900", "Born 1900 to 1900", "Born 1900–1900")]
    [InlineData("between 1890 and 1895 (est.)", "between 1890 and 1895 (est.)", "Born and died 1890 to 1895 (est.)", "Born and died 1890 to 1895 (est.)", "Born and died 1890–1895")]
    [InlineData("3 May 1900", "9 May 1900", "3 May 1900 – 9 May 1900", "1900–1900", "1900–1900")]
    [InlineData(null, "about 1900", "Died about 1900", "Died about 1900", "Died c. 1900")]
    [InlineData(null, null, "Dates not known", "Dates not known", "Dates not known")]
    public void Life_dates_keep_any_doubt_however_short(string? birth, string? death, string inFull, string inYears, string inFewLetters)
    {
        var dates = new LifeDates(Publish(birth), Publish(death));

        Assert.Equal((inFull, inYears, inFewLetters), (dates.InFull, dates.InYears, dates.InFewLetters));
    }

    [Theory]
    [InlineData("<dateval val='????-03-02'/>", "2 March (year not known)")]
    [InlineData("<dateval val='0000-03-02'/>", "2 March (year not known)")]
    [InlineData("<dateval val='????-03' type='about'/>", "about March (year not known)")]
    [InlineData("<datespan start='' stop='1905'/>", "from an unknown date to 1905")]
    public void A_date_with_a_part_missing_says_so(string xml, string expected)
    {
        var date = Read(xml);
        var published = new PublishedDate(date.Text, date.Written);

        Assert.Equal(expected, date.Text);
        Assert.NotNull(date.Problem);
        Assert.Null(date.Year);
        Assert.Null(PublishedDate.OfYearOnly(date));
        Assert.Equal("Died 1970", new LifeDates(published, Publish("1970")).InYears);
        Assert.Equal($"Born {expected}, died 1970", new LifeDates(published, Publish("1970")).InFull);
    }

    [Fact]
    public void Estimated_and_calculated_dates_read_the_same_but_are_kept_apart()
    {
        var (estimated, calculated) = (Read("<dateval val='1900' quality='estimated'/>"), Read("<dateval val='1900' quality='calculated'/>"));

        Assert.Equal("1900 (est.)", estimated.Text);
        Assert.Equal(estimated.Text, calculated.Text);
        Assert.Equal((DateQuality.Estimated, DateQuality.Calculated), (estimated.Written!.Quality, calculated.Written!.Quality));
    }

    [Theory]
    [InlineData("about 1927", "about 1927")]
    [InlineData("9 April 1927", "1927")]
    [InlineData("1927 (est.)", null)]
    [InlineData("between 1925 and 1927", null)]
    [InlineData("before 1927", null)]
    public void Only_a_simple_date_has_a_single_year(string date, string? expected) => Assert.Equal(expected, Publish(date)!.Parts!.SingleYear?.ToString());

    private static PublishedDate? Publish(string? words) => words is null ? null : SampleDates.Publish(words);

    private static EventDate Read(string xml) => GrampsDateReader.ReadFrom(XElement.Parse($"<event>{xml}</event>"))!;
}
