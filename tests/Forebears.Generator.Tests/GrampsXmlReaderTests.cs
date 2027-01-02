using System.IO.Compression;
using System.Text;
using Forebears.Generator.Gramps;
using Forebears.Generator.Model;

namespace Forebears.Generator.Tests;

public class GrampsXmlReaderTests
{
    private const string Xml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE database PUBLIC "-//Gramps//DTD Gramps XML 1.7.2//EN" "http://gramps-project.org/xml/1.7.2/grampsxml.dtd">
        <database xmlns="http://gramps-project.org/xml/1.7.2/">
          <tags><tag handle="_t" name="TAG 1"/></tags>
          <events>
            <event handle="_birth" id="E1"><type>Birth</type><dateval val="1900"/></event>
            <event handle="_death" id="E2" priv="1"><type>Death</type></event>
            <event handle="_marriage" id="E3"><type>Marriage</type></event>
          </events>
          <people>
            <person handle="_child" id="I1" priv="1">
              <gender>F</gender>
              <name alt="1"><first>Alias</first></name>
              <name><first>Ann</first><surname prefix="van">Berg</surname><suffix>Jr</suffix></name>
              <eventref hlink="_birth" role="Primary" priv="1"/>
              <tagref hlink="_t"/>
            </person>
            <person handle="_father" id="I2">
              <gender>M</gender>
              <eventref hlink="_death" role="Primary"/>
              <eventref hlink="_birth" role="Witness"/>
              <eventref hlink="_missing" role="Primary"/>
            </person>
            <person handle="_mother" id="I3"><gender>F</gender></person>
          </people>
          <families>
            <family handle="_f" id="F1">
              <father hlink="_father"/><mother hlink="_mother"/>
              <eventref hlink="_marriage" role="Family"/>
              <childref hlink="_child" mrel="Adopted"/>
            </family>
          </families>
        </database>
        """;

    [Fact]
    public void Reads_people_and_their_privacy()
    {
        var tree = Read(Encoding.UTF8.GetBytes(Xml));
        var child = tree.People[0];
        var father = tree.People[1];

        Assert.Equal("Ann van Berg Jr", child.DisplayName);
        Assert.Equal(Gender.Female, child.Gender);
        Assert.Equal(["TAG 1"], child.TagNames);
        Assert.True(child.IsPrivate);
        Assert.True(Assert.Single(child.OwnEvents).IsPrivate);
        Assert.False(father.IsPrivate);
        Assert.True(Assert.Single(father.OwnEvents).IsPrivate);
        Assert.Equal("Unnamed person", father.DisplayName);
        Assert.Equal(("Person I2", "Witness"), Assert.Single(tree.SkippedEventLinks) is var link ? (link.Owner, link.Role) : default);
        Assert.Contains(tree.Problems, problem => problem.Contains("I2") && problem.Contains("not in the export"));
    }

    [Fact]
    public void Missing_relationship_means_birth_and_each_parent_is_separate()
    {
        var family = Assert.Single(Read(Encoding.UTF8.GetBytes(Xml)).Families);

        Assert.Equal(["Birth", "Adopted"], family.ParentLinks.Select(link => link.Relationship));
        Assert.Equal("Marriage", Assert.Single(family.Events).Type);
    }

    [Fact]
    public void Gzipped_and_plain_exports_give_the_same_tree()
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionMode.Compress))
        {
            gzip.Write(Encoding.UTF8.GetBytes(Xml));
        }

        var plainTree = Read(Encoding.UTF8.GetBytes(Xml));
        var gzippedTree = Read(compressed.ToArray());

        Assert.Equal(plainTree.People.Select(person => person.ToString()), gzippedTree.People.Select(person => person.ToString()));
        Assert.Equal(plainTree.Problems, gzippedTree.Problems);
    }

    [Theory]
    [InlineData("not xml")]
    [InlineData("<database/>")]
    [InlineData("<html xmlns='http://gramps-project.org/xml/1.7.2/'/>")]
    public void Other_files_give_a_plain_message(string content)
    {
        Assert.Throws<UserFacingException>(() => Read(Encoding.UTF8.GetBytes(content)));
    }

    private static FamilyTree Read(byte[] content) => GrampsXmlReader.Read(new MemoryStream(content));
}
