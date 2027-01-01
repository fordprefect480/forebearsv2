using System.Text.Json;
using Forebears.Generator.Publishing;
using Forebears.Generator.Reporting;
using Forebears.Generator.Site;

namespace Forebears.Generator.Tests;

/// <summary>The tree's data, who is in each view of it, and how relatives are described.</summary>
public sealed class FamilyTreePageTests
{
    private static readonly ReportData Data = Samples.ReadWebsiteFamily();

    private static readonly string Script = TreeData.Create(Data.Site);

    [Fact]
    public void Living_people_have_only_a_name_sex_line_branches_page_and_parents_in_the_tree_data()
    {
        var livingPeople = Data.LivingStatuses.Where(entry => entry.Value.IsLiving).Select(entry => entry.Key.GrampsId).ToHashSet();
        var entries = ReadTreeData().GetProperty("people").EnumerateArray().Where(person => livingPeople.Contains(person.GetProperty("id").GetString()!)).ToList();

        Assert.NotEmpty(entries);
        Assert.All(entries, person => Assert.Empty(person.EnumerateObject().Select(property => property.Name).Except(["id", "name", "surname", "sex", "line", "branches", "page", "parents"])));
    }

    [Theory]
    [InlineData("", "male")]
    [InlineData("priv=\"1\"", null)]
    public void A_living_person_s_sex_is_given_unless_their_name_is_private(string namePrivacy, string? expected)
    {
        var script = TreeData.Create(Samples.BuildSite($"""
            <people>
            <person handle="_a" id="I1"><gender>M</gender><name type="Birth Name" {namePrivacy}><first>Abe</first><surname>Old</surname></name></person>
            </people>
            """));
        var person = JsonDocument.Parse(script["const treeData = ".Length..].TrimEnd().TrimEnd(';')).RootElement.GetProperty("people")[0];

        Assert.Equal(expected, person.TryGetProperty("sex", out var sex) ? sex.GetString() : null);
    }

    [Fact]
    public void The_tree_data_never_mentions_someone_private_or_a_living_persons_adoption()
    {
        Assert.DoesNotContain("I0029", Script);
        Assert.DoesNotContain("adopt", Script);
    }

    [Fact]
    public void Summaries_in_the_tree_are_the_same_as_on_each_persons_page()
    {
        var summaries = ReadTreeData().GetProperty("people").EnumerateArray()
            .ToDictionary(person => person.GetProperty("id").GetString()!, person => person.TryGetProperty("summary", out var summary) ? summary.GetString() : null);

        Assert.Contains(summaries.Values, summary => summary is not null);
        Assert.All(Data.Site.People, person => Assert.Equal(person.Summary, summaries[person.Link.GrampsId]));
    }

    [Fact]
    public void Everyone_the_tree_data_refers_to_is_in_it()
    {
        var data = ReadTreeData();
        var ids = data.GetProperty("people").EnumerateArray().Select(person => person.GetProperty("id").GetString()).ToHashSet();

        Assert.All(data.GetProperty("families").EnumerateArray(), family =>
        {
            Assert.All(family.GetProperty("partners").EnumerateArray(), partner => Assert.Contains(partner.GetString(), ids));
            Assert.All(family.GetProperty("children").EnumerateArray(), child => Assert.Contains(child.GetProperty("id").GetString(), ids));
        });
        Assert.Equal(["I0001", "I0002", "I0003", "I0004"], data.GetProperty("startsByLine").EnumerateArray().Select(id => id.GetString()));
    }

    [Fact]
    public void The_tree_opens_on_the_first_side_s_person_if_the_default_person_is_private()
    {
        var site = ReportData.Create(Data.Tree, Data.Settings with { DefaultPersonGrampsId = "I0029" }, Samples.Today).Site;

        Assert.Equal("I0001", site.TreeStart.GrampsId);
    }

    [Fact]
    public void Children_are_joined_to_the_right_couple()
    {
        Assert.Equal("Emma: Frank + Grace; Ian: Frank + Helen; Jack: Frank + Helen", DescribeChildren("I0006"));
        var children = DescribeChildren("I0008").Split("; ");
        Assert.Contains("Arthur: William + Edith", children);
        Assert.Contains("Reginald: William + Wilhelmina", children);

        // Each child is listed with the parent and partner they are joined to.
        static string DescribeChildren(string person) => RunView(person, "down: 1, mostChildren: 99", """
            const names = new Map(view.nodes.filter(node => node.data.kind === 'person').map(node => [node.id, data.people.find(person => person.id === node.data.person).name.split(' ')[0]]));
            view.nodes.filter(node => view.nodes[0].rels.children.includes(node.id)).map(node => `${names.get(node.id)}: ${node.rels.parents.map(id => names.get(id)).join(' + ')}`).join('; ')
            """);
    }

    [Fact]
    public void Cousins_who_married_make_their_ancestors_appear_twice() =>
        Assert.Equal("I0008 I0009", RunView("I0019", "", "[...view.counts].filter(([, count]) => count === 2).map(([id]) => id).sort().join(' ')"));

    [Fact]
    public void Every_card_has_an_id_of_its_own_and_every_link_leads_to_a_card() =>
        Assert.Equal("true", RunView("I0008", "down: 5, mostChildren: 99", """
            const ids = new Set(view.nodes.map(node => node.id));
            ids.size === view.nodes.length && view.nodes.every(node => [...node.rels.parents, ...node.rels.children, ...node.rels.spouses].every(id => ids.has(id)))
            """));

    [Theory]
    [InlineData("side: 1", "Birch Line, Calder Line")]
    [InlineData("side: 1, open: new Set(['3'])", "Birch Line, Dunmore Line")]
    [InlineData("side: 2", "Ashford Line, Calder Line")]
    [InlineData("side: null", "")]
    public void Stubs_stand_where_the_tree_leaves_the_reader_s_side(string options, string expected) =>
        Assert.Equal(expected, RunView("I0005", options, "view.nodes.filter(node => node.data.kind === 'stub' && node.data.child === undefined && node.data.parent === undefined).map(node => node.data.label).sort().join(', ')"));

    [Theory]
    [InlineData("mostChildren: 3", "I0001 I0013 I0014 I0046 I0047 I0048 more: 13 more children")]
    [InlineData("mostChildren: 3, keep: 'I0040'", "I0001 I0013 I0040 I0046 I0047 I0048 more: 13 more children")]
    [InlineData("mostChildren: 15", "all")]
    public void Large_families_fold_but_keep_those_with_children_and_whoever_the_reader_came_from(string options, string expected) =>
        Assert.Equal(expected, RunView("I0008", $"down: 1, {options}", """
            const children = view.nodes.filter(node => view.nodes[0].rels.children.includes(node.id));
            const folded = children.find(node => node.data.kind === 'more');
            folded === undefined ? 'all' : `${children.filter(node => node !== folded).map(node => node.id).sort().join(' ')} more: ${folded.data.label}`
            """));

    /// <summary>Each is given as the parents above it, and what it says.</summary>
    [Theory]
    [InlineData("I0005", "down: 3", "")]
    [InlineData("I0006", "down: 0", "I0006+I0007 Children, I0006+I0021 Children")]
    [InlineData("I0001", "down: 1", "I0006+I0007 Children, I0006+I0021 Children")]
    public void A_box_for_children_stands_below_every_couple_in_the_bottom_row_who_has_them(string person, string options, string expected) =>
        Assert.Equal(expected, RunView(person, options, """
            const people = new Map(view.nodes.map(node => [node.id, node.data.person]));
            view.nodes.filter(node => node.data.parent !== undefined).map(box => `${box.rels.parents.map(id => people.get(id)).join('+')} ${box.data.label}`).sort().join(', ')
            """));

    [Fact]
    public void Opening_a_box_adds_only_those_children_with_boxes_of_their_own() =>
        Assert.Equal("added: I0006 I0007 I0021, new boxes: I0006 I0006", RunView("I0008", "down: 1, mostChildren: 99", """
            const { opens } = view.nodes.find(node => node.data.parent === 'I0001').data;
            const opened = createTreeView(createTreeIndex(data), data.lineNames, { person: 'I0008', up: 3, down: 1, side: null, open: new Set([opens]), unfolded: new Set(), mostChildren: 99, keep: null });
            const list = (view, key) => view.nodes.map(node => node.data[key]).filter(id => id !== undefined).sort();
            const before = list(view, 'person');
            `added: ${list(opened, 'person').filter(id => !before.includes(id)).join(' ')}, new boxes: ${list(opened, 'parent').filter(id => !list(view, 'parent').includes(id)).join(' ')}`
            """));

    /// <summary>Each is given as the person below it, and whose parents it adds when it is opened.</summary>
    [Theory]
    [InlineData("I0005", "up: 0", "I0005")]
    [InlineData("I0005", "up: 1", "I0006 I0007")]
    [InlineData("I0005", "up: 1, side: 1", "I0006 I0007")]
    [InlineData("I0005", "up: 3", "I0026")]
    [InlineData("I0005", "up: 4", "")]
    public void A_box_for_parents_stands_above_everyone_in_the_top_row_who_has_them(string person, string options, string expected) =>
        Assert.Equal(expected, RunView(person, options, """
            const boxes = view.nodes.filter(node => node.data.child !== undefined);
            if (boxes.some(box => !view.nodes.some(node => node.id === box.rels.children[0] && node.data.person === box.data.child))) throw new Error("A box is above the wrong person");
            boxes.map(box => box.data.child).sort().join(' ')
            """));

    [Theory]
    [InlineData("side: null")]
    [InlineData("side: 1")]
    public void Opening_a_box_adds_only_those_parents_with_boxes_of_their_own(string side) =>
        Assert.Equal("I0003 I0004 I0005 I0006 I0007, boxes: I0003 I0004 I0006", RunView("I0005", $"up: 1, {side}", $$"""
            const { opens } = view.nodes.find(node => node.data.child === 'I0007').data;
            const opened = createTreeView(createTreeIndex(data), data.lineNames, { person: 'I0005', up: 1, down: 3, {{side}}, open: new Set([opens]), unfolded: new Set(), mostChildren: 5, keep: null });
            const list = key => opened.nodes.map(node => node.data[key]).filter(id => id !== undefined).sort().join(' ');
            `${list('person')}, boxes: ${list('child')}`
            """));

    [Theory]
    [InlineData("I0005", "I0006", "Frank Ashford is your father.")]
    [InlineData("I0005", "I0001", "Arthur Ashford is your grandfather.")]
    [InlineData("I0005", "I0008", "William Ashford is your great-grandfather.")]
    [InlineData("I0008", "I0005", "Emma Ashford is your great-granddaughter.")]
    [InlineData("I0005", "I0014", "Nora Ashford is your great-aunt. You both descend from William Ashford and Edith Moss.")]
    [InlineData("I0014", "I0006", "Frank Ashford is your nephew. You both descend from William Ashford and Edith Moss.")]
    [InlineData("I0005", "I0016", "Peter Price is your first cousin once removed. You both descend from William Ashford and Edith Moss.")]
    [InlineData("I0005", "I0019", "Thomas Price is your second cousin. You both descend from William Ashford and Edith Moss.")]
    [InlineData("I0005", "I0023", "Jack Ashford is your half-brother. You both descend from Frank Ashford.")]
    [InlineData("I0001", "I0046", "Reginald Ashford is your half-brother. You both descend from William Ashford.")]
    [InlineData("I0005", "I0015", "Owen Price is your great-aunt’s partner.")]
    [InlineData("I0006", "I0007", "Grace Calder is your partner.")]
    [InlineData("I0006", "I0003", "Charles Calder is your partner’s father.")]
    [InlineData("I0022", "I0006", "Frank Ashford is your stepfather.")]
    [InlineData("I0022", "I0001", "Arthur Ashford is your grandfather through a step family.")]
    [InlineData("I0024", "I0003", "Charles Calder is your foster father.")]
    public void Relationships_are_named_with_the_ancestors_shared(string me, string other, string expected) =>
        Assert.Equal(expected, Describe(Script, me, other));

    /// <summary>The same as for anyone unrelated, so that nothing hints at someone private.</summary>
    [Fact]
    public void No_relationship_is_given_through_someone_private()
    {
        const string people = """
            <person handle="_a" id="I1"><gender>M</gender><name type="Birth Name"><first>Abe</first><surname>Old</surname></name></person>
            <person handle="_b" id="I2" {0}><gender>M</gender><name type="Birth Name"><first>Bob</first><surname>Old</surname></name></person>
            <person handle="_c" id="I3"><gender>M</gender><name type="Birth Name"><first>Cal</first><surname>Old</surname></name></person>
            """;
        const string families = """
            <families>
            <family handle="_f1" id="F1"><father hlink="_a"/><childref hlink="_b"/></family>
            <family handle="_f2" id="F2"><father hlink="_b"/><childref hlink="_c"/></family>
            </families>
            """;
        string DescribeWith(string privacy) =>
            Describe(TreeData.Create(Samples.BuildSite($"<people>{people.Replace("{0}", privacy)}</people>{families}")), "I3", "I1");

        Assert.Equal("Abe Old is your grandfather.", DescribeWith(""));
        Assert.Equal("null", DescribeWith("priv=\"1\""));
    }

    /// <summary>In the places where family-chart puts someone with up to five partners, and their children.</summary>
    [Fact]
    public void Lines_from_different_marriages_never_cross() =>
        Assert.Equal("0", BrowserScript.Run(["marriage-lines.js"], """
            let worst = 0;
            const tryAll = families => {
              if (families.length > 1) {
                const total = families.reduce((sum, count) => sum + count, 0);
                let next = -(total - 1) / 2;
                const marriages = families.map((count, position) => ({
                  start: position - families.length / 2 + (position === 0 ? 0 : 0.5),
                  children: Array.from({ length: count }, () => next++),
                }));
                worst = Math.max(worst, countCrossings(arrangeMarriages(marriages)));
              }
              if (families.length < 5) {
                [1, 2, 7].forEach(count => tryAll([...families, count]));
              }
            };
            tryAll([]);
            worst
            """));

    [Fact]
    public void Each_person_s_page_leads_to_them_in_the_tree()
    {
        var people = Data.Site.People.Where(person => person.Parents.Count + person.Couples.Count > 0).ToList();

        Assert.NotEmpty(people);
        Assert.All(people, person => Assert.Contains($"href=\"../tree/index.html#person={person.Link.GrampsId}\"", PersonPage.Render(person, Data.Site).ToString()));
    }

    [Theory]
    [InlineData("William Charles John Ashford", "Ashford", "William Charles John|ASHFORD|William C. J.")]
    [InlineData("Mary Ashford PhD", "Ashford", "Mary|ASHFORD PhD|Mary")]
    [InlineData("Ashford Ashford", "Ashford", "Ashford|ASHFORD|Ashford")]
    [InlineData("Ann Ee-Lin McKay", "McKay", "Ann Ee-Lin|McKAY|Ann E.")]
    [InlineData("Zoë MacDonald-Birch", "MacDonald-Birch", "Zoë|MacDONALD-BIRCH|Zoë")]
    [InlineData("Élise Émilie de la Cruz", "de la Cruz", "Élise Émilie|DE LA CRUZ|Élise É.")]
    [InlineData("Sean P. O'Brien", "O'Brien", "Sean P.|O'BRIEN|Sean P.")]
    [InlineData("Ashford", "Ashford", "|ASHFORD|")]
    [InlineData("Old Tom", null, "Old Tom||Old T.")]
    public void A_card_has_first_names_then_the_surname_in_capitals(string name, string? surname, string expected) =>
        Assert.Equal(expected, BrowserScript.Run(["card-name.js"], $$"""
            const parts = splitCardName({{JsonSerializer.Serialize(name)}}, {{(surname is null ? "undefined" : JsonSerializer.Serialize(surname))}});
            [parts.given, parts.surname, shortenMiddleNames(parts.given)].join("|")
            """));

    [Theory]
    [InlineData("Born about 1850, died 1900", "c. 1850 – 1900")]
    [InlineData("Born 1850, died about 1900 (est.)", "1850 – c. 1900")]
    [InlineData("Born 1850, died 1900 (est.)", "1850 – c. 1900")]
    [InlineData("About 1907 – 1975", "c. 1907 – 1975")]
    [InlineData("Born 1892 to 1896 (est.), died 1960", "1892–1896 to 1960")]
    [InlineData("Born 1850 (est.), died before 1900 (est.)", "c. 1850 – before 1900")]
    [InlineData("Born and died 1890 to 1895 (est.)", "Born and died 1890–1895")]
    [InlineData("Died about 1900", "Died c. 1900")]
    public void Dates_that_do_not_fit_a_card_say_the_same_in_fewer_letters(string dates, string expected) =>
        Assert.Equal(expected, BrowserScript.Run(["card-name.js"], $"shortenDates({JsonSerializer.Serialize(dates)})"));

    private static string Describe(string script, string me, string other) =>
        BrowserScript.Run(["relationship.js"], $"{script}\ndescribeRelationship(treeData, '{me}', '{other}')");

    private static string RunView(string person, string options, string expression) => BrowserScript.Run(["tree-view.js"], $$"""
        {{Script}}
        const data = treeData;
        const view = createTreeView(createTreeIndex(data), data.lineNames, {
          person: '{{person}}', up: 3, down: 3, side: null, open: new Set(), unfolded: new Set(), mostChildren: 5, keep: null, {{options}}
        });
        {{expression}}
        """);

    private static JsonElement ReadTreeData() =>
        JsonDocument.Parse(Script["const treeData = ".Length..].TrimEnd().TrimEnd(';')).RootElement;
}
