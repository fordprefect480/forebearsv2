// Works out how two people are related. The tree and people's pages use it, and so do the tests.

// TreeData.cs writes the data that these first types describe, so change both together.

/** "differs" is for a child who is, for example, the stepchild of only one of a couple. */
type RelationshipKind = "adoption" | "step" | "foster" | "differs";

interface TreeRelative {
  readonly id: string;
  /** Words for readers, such as "stepparent". Set only when it is not by birth, as is the kind. */
  readonly relationship?: string;
  /** For where there is little room, such as "stepchild" for "stepchild of Frank Ashford". Left out if it is the same. */
  readonly shortRelationship?: string;
  readonly kind?: RelationshipKind;
}

interface TreePerson {
  readonly id: string;
  readonly name: string;
  /** Part of the name. Left out if none is recorded. */
  readonly surname?: string;
  /** Left out only for someone living. */
  readonly dates?: string;
  /** The same in fewer letters, for where there is little room. Left out if it is the same. */
  readonly shortDates?: string;
  /** Set if the dates only say that none are known. */
  readonly hasNoDates?: true;
  readonly line?: number;
  readonly branches: readonly number[];
  readonly page: string;
  /** Left out if it is not recorded, or for a living person whose name is private. */
  readonly sex?: "female" | "male";
  readonly portrait?: string;
  /** A few words about their life. Never given for a living person. */
  readonly summary?: string;
  readonly parents?: readonly TreeRelative[];
}

interface TreeFamily {
  readonly id: string;
  readonly partners: readonly string[];
  readonly children: readonly TreeRelative[];
}

interface TreeData {
  readonly lineNames: readonly string[];
  readonly start: string;
  readonly startsByLine: readonly string[];
  readonly people: readonly TreePerson[];
  readonly families: readonly TreeFamily[];
}

interface Kinship {
  /** How the other person is related to the reader, such as "great-aunt" or "partner of your great-aunt". */
  readonly words: string;
  /** The ancestors they share. Empty if one descends from the other, or they are related by marriage. */
  readonly shared: readonly string[];
  readonly distance: number;
}

interface Ancestor {
  readonly depth: number;
  /** The child of theirs that the line passes through. Null for the person themselves. */
  readonly through: string | null;
  /** The links on the way that are not by birth. */
  readonly links: readonly RelationshipKind[];
}

function isStepOrFoster(relative: TreeRelative): boolean {
  return relative.kind === "step" || relative.kind === "foster";
}

function findAncestors(people: ReadonlyMap<string, TreePerson>, start: string, includesStep: boolean): Map<string, Ancestor> {
  const found = new Map<string, Ancestor>([[start, { depth: 0, through: null, links: [] }]]);
  // A map can grow while it is read, and gives the nearest generations first.
  for (const [id, { depth, links }] of found) {
    for (const parent of people.get(id)?.parents ?? []) {
      if (people.has(parent.id) && !found.has(parent.id) && (includesStep || !isStepOrFoster(parent))) {
        found.set(parent.id, { depth: depth + 1, through: id, links: parent.kind === undefined ? links : [...links, parent.kind] });
      }
    }
  }

  return found;
}

function chooseWord(person: TreePerson, female: string, male: string, either: string): string {
  return person.sex === "female" ? female : person.sex === "male" ? male : either;
}

/** "Great-great-grandmother" is clear. With more than three, the number is easier to read. */
function addGreats(count: number, word: string): string {
  const addToEach = (prefix: string): string => word.split(" or ").map(part => prefix + part).join(" or ");
  return count <= 0 ? word : count <= 3 ? addToEach("great-".repeat(count)) : addToEach(`${count}× great-`);
}

function describeCousin(up: number, down: number): string {
  const names = ["first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth"];
  const degree = Math.min(up, down) - 1;
  const removed = Math.abs(up - down);
  const times = removed === 1 ? " once removed" : removed === 2 ? " twice removed" : removed > 2 ? ` ${removed} times removed` : "";
  return `${names[degree - 1] ?? `${degree}th`} cousin${times}`;
}

/** @param up The generations from the reader to the ancestor they share, and `down` from there to the other person. */
function nameRelative(person: TreePerson, up: number, down: number): string {
  if (down === 0) {
    return up === 1 ? chooseWord(person, "mother", "father", "parent")
      : addGreats(up - 2, chooseWord(person, "grandmother", "grandfather", "grandparent"));
  }

  if (up === 0) {
    return down === 1 ? chooseWord(person, "daughter", "son", "child")
      : addGreats(down - 2, chooseWord(person, "granddaughter", "grandson", "grandchild"));
  }

  if (up === 1 && down === 1) {
    return chooseWord(person, "sister", "brother", "brother or sister");
  }

  if (up === 1) {
    return addGreats(down - 2, chooseWord(person, "niece", "nephew", "niece or nephew"));
  }

  return down === 1 ? addGreats(up - 2, chooseWord(person, "aunt", "uncle", "aunt or uncle")) : describeCousin(up, down);
}

/** Two people with one shared ancestor may have half the usual link, or the other parent may just not be recorded. */
function addHalf(people: ReadonlyMap<string, TreePerson>, words: string, first: string, second: string): string {
  const findParents = (id: string): string[] => (people.get(id)?.parents ?? []).filter(parent => !isStepOrFoster(parent)).map(parent => parent.id).sort();
  const firstParents = findParents(first);
  const secondParents = findParents(second);
  if (firstParents.join() === secondParents.join()) {
    return words;
  }

  const half = words.split(" or ").map(word => `half-${word}`).join(" or ");
  return firstParents.length > 1 && secondParents.length > 1 ? half
    : /^(sister|brother)/.test(words) ? `${words} or ${half}`
    : words;
}

function addUnusualLink(words: string, links: readonly RelationshipKind[], generations: number): string {
  if (links.length === 0) {
    return words;
  }

  if (generations === 1) {
    return links[0] === "step" ? `step${words}` : links[0] === "foster" ? `foster ${words}`
      : /^(mother|father|parent)$/.test(words) ? `adoptive ${words}` : `adopted ${words}`;
  }

  const kinds = [links.includes("step") ? "step" : null, links.includes("foster") ? "foster" : null].filter(kind => kind !== null);
  return kinds.length === 0 ? words : `${words} through a ${kinds.join(" and ")} family`;
}

function findKinship(people: ReadonlyMap<string, TreePerson>, me: string, other: string, includesStep: boolean): Kinship | null {
  const mine = findAncestors(people, me, includesStep);
  const theirs = findAncestors(people, other, includesStep);
  let nearest: string[] = [];
  let distance = Infinity;
  for (const [id, { depth }] of mine) {
    const sum = depth + (theirs.get(id)?.depth ?? Infinity);
    if (sum < distance) {
      nearest = [id];
      distance = sum;
    } else if (sum === distance && sum !== Infinity && depth === mine.get(nearest[0])!.depth) {
      nearest.push(id);
    }
  }

  if (nearest.length === 0) {
    return null;
  }

  const fromMe = mine.get(nearest[0])!;
  const fromThem = theirs.get(nearest[0])!;
  const links = [...fromMe.links, ...fromThem.links];
  const words = nameRelative(people.get(other)!, fromMe.depth, fromThem.depth);
  const isSideways = fromMe.through !== null && fromThem.through !== null;
  return {
    words: isSideways && nearest.length === 1 && links.every(link => link === "adoption")
      ? addHalf(people, words, fromMe.through!, fromThem.through!)
      : addUnusualLink(words, links, distance),
    shared: isSideways ? nearest : [],
    distance,
  };
}

/** Returns null if there is no link, which may only mean that it runs through someone private. */
function findRelationship(data: TreeData, me: string, other: string): Kinship | null {
  const people = new Map(data.people.map(person => [person.id, person]));
  if (me === other || !people.has(me) || !people.has(other)) {
    return null;
  }

  const findPartners = (id: string): string[] => data.families.filter(family => family.partners.includes(id)).flatMap(family => family.partners.filter(partner => partner !== id));
  const findByFamily = (from: string, to: string): Kinship | null => findKinship(people, from, to, false) ?? findKinship(people, from, to, true);

  const byBirth = findKinship(people, me, other, false);
  if (byBirth !== null) {
    return byBirth;
  }

  if (findPartners(me).includes(other)) {
    return { words: "partner", shared: [], distance: 1 };
  }

  const byStep = findKinship(people, me, other, true);
  if (byStep !== null) {
    return byStep;
  }

  const byMarriage = [
    ...findPartners(other).map(partner => ({ kinship: findByFamily(me, partner), describe: (words: string) => `${words}’s partner` })),
    ...findPartners(me).map(partner => ({ kinship: findByFamily(partner, other), describe: (words: string) => `partner’s ${words}` })),
  ].filter((entry): entry is { kinship: Kinship; describe: (words: string) => string } => entry.kinship !== null)
    .sort((first, second) => first.kinship.distance - second.kinship.distance);
  return byMarriage.length === 0 ? null
    : { words: byMarriage[0].describe(byMarriage[0].kinship.words), shared: [], distance: byMarriage[0].kinship.distance + 1 };
}

/** For example, "Nora Ashford is your great-aunt. You both descend from William Ashford and Edith Moss." */
function describeRelationship(data: TreeData, me: string, other: string): string | null {
  const findName = (id: string): string => data.people.find(person => person.id === id)!.name;
  const kinship = findRelationship(data, me, other);
  if (kinship === null) {
    return null;
  }

  const names = kinship.shared.map(findName);
  const shared = names.length === 0 ? "" : ` You both descend from ${names.length === 1 ? names[0] : `${names.slice(0, -1).join(", ")} and ${names[names.length - 1]}`}.`;
  return `${findName(other)} is your ${kinship.words}.${shared}`;
}
