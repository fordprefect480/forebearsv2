namespace Forebears.Generator.Tests;

/// <summary>
/// Relationships that the sample family does not have, and how the browser remembers the reader.
/// <see cref="FamilyTreePageTests"/> checks the ones it does have.
/// </summary>
public sealed class RelationshipTests
{
    /// <param name="family">
    /// Each person and their parents, such as "fMe: mDad, fMum". The first letter of a name is their sex: f, m, or x if it
    /// is not published. A parent may have a kind, as in "mDad (adoptive parent)".
    /// </param>
    [Theory]
    // Brothers, sisters and first cousins
    [InlineData("xMe: mDad, fMum; fSue: mDad, fMum", "fSue", "sister", "mDad fMum")]
    [InlineData("xMe: mDad, fMum; mBob: fMum, mDad", "mBob", "brother", "mDad fMum")]
    [InlineData("xMe: mDad, fMum; xKim: mDad, fMum", "xKim", "brother or sister", "mDad fMum")]
    [InlineData("xMe: mDad; mDad: mPop, fNan; fAda: mPop, fNan; xKim: fAda", "xKim", "first cousin", "mPop fNan")]
    // Half relatives, which are certain only if both people have two parents recorded
    [InlineData("xMe: mDad, fMum; fSue: mDad, fEve", "fSue", "half-sister", "mDad")]
    [InlineData("xMe: mDad, fMum; fSue: mDad", "fSue", "sister or half-sister", "mDad")]
    [InlineData("xMe: mDad; fSue: mDad, fEve", "fSue", "sister or half-sister", "mDad")]
    [InlineData("xMe: mDad; fSue: mDad", "fSue", "sister", "mDad")]
    [InlineData("xMe: mDad, fMum; xKim: mDad", "xKim", "brother or sister or half-brother or half-sister", "mDad")]
    [InlineData("xMe: mDad; mDad: mPop, fNan; fAda: mPop, fEve", "fAda", "half-aunt", "mPop")]
    [InlineData("xMe: mDad; mDad: mPop, fNan; fAda: mPop", "fAda", "aunt", "mPop")]
    [InlineData("xMe: mDad, fMum, mTed (stepparent); fSue: mDad, fMum", "fSue", "sister", "mDad fMum")]
    // Adoption, which is named only between a parent and child
    [InlineData("xMe: fMum (adoptive parent)", "fMum", "adoptive mother", "")]
    [InlineData("fSue: xMe (adoptive parent)", "fSue", "adopted daughter", "")]
    [InlineData("xMe: fMum (adoptive parent); fMum: fNan", "fNan", "grandmother", "")]
    [InlineData("xMe: mDad, fMum; fSue: mDad (adoptive parent), fMum (adoptive parent)", "fSue", "sister", "mDad fMum")]
    // Distant ancestors and cousins
    [InlineData("xMe: xA; xA: xB; xB: xC; xC: xD; xD: fE", "fE", "great-great-great-grandmother", "")]
    [InlineData("xMe: xA; xA: xB; xB: xC; xC: xD; xD: xE; xE: fF", "fF", "4× great-grandmother", "")]
    [InlineData("xMe: xA; xA: xB; xB: xC; xC: xD; xD: xE; xE: xF", "xF", "4× great-grandparent", "")]
    [InlineData("xMe: xDad; xDad: mPop; xAda: mPop; xB: xAda; xC: xB; xD: xC", "xD", "first cousin twice removed", "mPop")]
    [InlineData("xMe: xDad; xDad: mPop; xAda: mPop; xB: xAda; xC: xB; xD: xC; xE: xD", "xE", "first cousin 3 times removed", "mPop")]
    // Related in two ways, as a brother of one parent and a cousin of the other: the closest counts
    [InlineData("xMe: fMum, mDad; mDad: mPop; mTed: mPop; fMum: fNan; mPop: mOld; fNan: mOld", "mTed", "uncle", "mPop")]
    // By birth counts before a closer link by step family
    [InlineData("xMe: mDad, mTed (stepparent); mDad: mPop; mPop: mTed", "mTed", "great-grandfather", "")]
    public void The_closest_relationship_is_named(string family, string other, string words, string shared) =>
        Assert.Equal($"{words}|{shared}", Run(family, $$"""
            const found = findRelationship(treeData, 'xMe', '{{other}}');
            `${found.words}|${found.shared.join(" ")}`
            """));

    [Fact]
    public void Unrelated_people_themselves_and_unknown_people_have_no_relationship() =>
        Assert.Equal("null null null", Run("xMe: mDad; fEve: fAnn", """
            ["fEve", "xMe", "nobody"].map(other => String(describeRelationship(treeData, "xMe", other))).join(" ")
            """));

    [Fact]
    public void The_browser_remembers_and_forgets_the_reader() =>
        Assert.Equal("null true I5 true null", Run("", $$"""
            {{Storage}}
            globalThis.dispatchEvent = () => {};
            [readMe(), chooseMe({ id: "I5", name: "Me", branches: [] }), readMe(), chooseMe(null), readMe()].map(String).join(" ")
            """));

    [Fact]
    public void A_browser_that_refuses_to_store_anything_causes_no_error() =>
        Assert.Equal("null false false", Run("", """
            Object.defineProperty(globalThis, "localStorage", { configurable: true, get() { throw new Error("Refused"); } });
            [readMe(), chooseMe({ id: "I5", name: "Sue", branches: [1] }), chooseMe(null)].map(String).join(" ")
            """));

    [Theory]
    [InlineData("xMe", "fSue", "false|Sue is your sister. You both descend from Dad and Mum.|1 download")]
    [InlineData("xMe", "xMe", "false|This is you.|1 download")]
    [InlineData("xMe", "fEve", "true|null|1 download")]
    [InlineData(null, "fSue", "true|null|0 download")]
    public void A_persons_page_says_how_they_are_related_only_to_readers_who_said_who_they_are(string? me, string person, string expected)
    {
        var pageScript = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Site", "assets", "scripts", "this-is-me.js"));

        Assert.Equal(expected, Run("xMe: mDad, fMum; fSue: mDad, fMum; fEve: fAnn", $$"""
            {{Storage}}
            globalThis.dispatchEvent = globalThis.addEventListener = () => {};
            chooseMe({{(me is null ? "null" : $"{{ id: '{me}', name: 'Me', branches: [] }}")}});
            const place = { dataset: { person: "{{person}}" }, hidden: true, textContent: null };
            let downloads = 0;
            globalThis.document = {
              currentScript: { dataset: { tree: "tree-data.js" } },
              getElementById: id => id === "relationship" ? place : null,
              createElement: () => ({ addEventListener(_, loaded) { this.loaded = loaded; } }),
              head: { append(script) { downloads++; script.loaded(); } },
            };
            {{pageScript}}
            `${place.hidden}|${place.textContent}|${downloads} download`
            """));
    }

    [Theory]
    [InlineData("2", "2 Sue")]
    [InlineData("3 4", "everyone Sue")]
    [InlineData("1 2 3 4", "everyone Sue")]
    [InlineData("", "everyone Sue")]
    public void Saying_who_you_are_shows_your_side_or_everyone_if_you_have_several(string sides, string expected) =>
        Assert.Equal($"{expected}, then null {expected.Split(' ')[0]} null", Run("", $$"""
            {{Storage}}
            globalThis.dispatchEvent = () => {};
            stored.set(sideStorageName, "1");
            chooseMe({ id: "I5", name: "Sue", line: 2, branches: "{{sides}}".split(" ").filter(Boolean).map(Number) });
            const first = `${stored.get(sideStorageName)} ${readMeCard().name}`;
            chooseMe(null);
            `${first}, then ${readMe()} ${stored.get(sideStorageName)} ${readMeCard()}`
            """));

    [Theory]
    [InlineData("I5", "I5 New name, side 3")]
    [InlineData("I9", "null undefined, side 3")]
    public void A_rebuilt_site_updates_the_reader_s_name_or_forgets_them_and_keeps_their_side(string me, string expected) =>
        Assert.Equal(expected, Run("", $$"""
            {{Storage}}
            globalThis.dispatchEvent = () => {};
            stored.set(meStorageName, "{{me}}");
            stored.set(sideStorageName, "3");
            refreshMe([{ id: "I5", name: "New name", branches: [1] }]);
            `${readMe()} ${readMeCard()?.name}, side ${stored.get(sideStorageName)}`
            """));

    private const string Storage = """
        const stored = new Map();
        Object.defineProperty(globalThis, "localStorage", { configurable: true, value: {
          getItem: name => stored.get(name) ?? null, setItem: (name, value) => stored.set(name, value), removeItem: name => stored.delete(name),
        } });
        """;

    private static string Run(string family, string code) => BrowserScript.Run(["me.js", "relationship.js"], $$"""
        const parentsById = new Map();
        for (const entry of "{{family}}".split("; ").filter(text => text !== "")) {
          const [id, parents] = entry.split(": ");
          parentsById.set(id, parents.split(", ").map(text => {
            const [, parent, relationship] = /^(\w+)(?: \((.+)\))?$/.exec(text);
            return { id: parent, relationship };
          }));
        }
        const ids = new Set([...parentsById].flatMap(([id, parents]) => [id, ...parents.map(parent => parent.id)]));
        const treeData = { families: [], people: [...ids].map(id => ({
          id, name: id.slice(1), branches: [], sex: { f: "female", m: "male" }[id[0]], parents: parentsById.get(id),
        })) };
        {{code}}
        """);
}
