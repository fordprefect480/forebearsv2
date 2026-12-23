using System.Xml.Linq;
using Forebears.Generator.Gramps;

namespace Forebears.Generator.Tests;

public class GrampsDateReaderTests
{
    [Theory]
    [InlineData("<dateval val='1900-02-03'/>", "1900-02-03", "1900-02-03")]
    [InlineData("<dateval val='1900-02'/>", "1900-02-01", "1900-02-28")]
    [InlineData("<dateval val='1900'/>", "1900-01-01", "1900-12-31")]
    [InlineData("<dateval val='1900' type='before'/>", null, "1900-12-31")]
    [InlineData("<dateval val='1900' type='after'/>", "1900-01-01", null)]
    [InlineData("<dateval val='1900' type='about'/>", "1890-01-01", "1910-12-31")]
    [InlineData("<dateval val='1900' quality='estimated'/>", "1890-01-01", "1910-12-31")]
    [InlineData("<dateval val='1900' quality='calculated'/>", "1890-01-01", "1910-12-31")]
    [InlineData("<daterange start='1900' stop='1905-06'/>", "1900-01-01", "1905-06-30")]
    [InlineData("<datespan start='1900' stop='1905'/>", "1900-01-01", "1905-12-31")]
    [InlineData("<dateval val='1700-02-29' cformat='Julian'/>", "1700-03-11", "1700-03-11")]
    [InlineData("<dateval val='1721' dualdated='1'/>", "1720-01-01", "1722-12-31")]
    [InlineData("<dateval val='1721' newyear='Mar25'/>", "1720-01-01", "1722-12-31")]
    public void Finds_the_limits_of_a_date(string xml, string? earliest, string? latest)
    {
        var date = GrampsDateReader.ReadFrom(XElement.Parse($"<event>{xml}</event>"))!;

        Assert.Equal(earliest, date.Earliest?.ToString("yyyy-MM-dd"));
        Assert.Equal(latest, date.Latest?.ToString("yyyy-MM-dd"));
        Assert.Null(date.Problem);
    }

    [Theory]
    [InlineData("<datestr val='in the spring of 1900'/>")]
    [InlineData("<dateval val='1350' cformat='Islamic'/>")]
    [InlineData("<dateval val='0008' cformat='French Republican'/>")]
    [InlineData("<dateval val='0000-05-01'/>")]
    [InlineData("<dateval val='????-05-01'/>")]
    [InlineData("<dateval val='1900-02-30'/>")]
    [InlineData("<dateval val='1900' type='something new'/>")]
    public void Reports_dates_it_cannot_use_safely(string xml)
    {
        var date = GrampsDateReader.ReadFrom(XElement.Parse($"<event>{xml}</event>"))!;

        Assert.Null(date.Earliest);
        Assert.Null(date.Latest);
        Assert.NotNull(date.Problem);
    }

    [Fact]
    public void Missing_date_is_not_a_problem()
    {
        Assert.Null(GrampsDateReader.ReadFrom(new XElement("event")));
    }
}
