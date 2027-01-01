// Chooses who is in one view of the tree, in the form that family-chart takes. The tests use it too.

declare const treeData: TreeData;

interface TreeViewOptions {
  readonly person: string;
  /** How many generations to show above and below. Opened families come on top of these. */
  readonly up: number;
  readonly down: number;
  /** The reader's side of the family, or null for everyone. */
  readonly side: number | null;
  /** What the reader has opened from stubs: the numbers of lines, and the IDs of families. */
  readonly open: ReadonlySet<string>;
  /** Families whose children are all shown. */
  readonly unfolded: ReadonlySet<string>;
  /** More children than this are folded away, though never just one. */
  readonly mostChildren: number;
  /** Someone who must not be folded away, because the reader has just come from them. */
  readonly keep: string | null;
}

interface TreeCard {
  readonly kind: "person" | "stub" | "more";
  /** Set for a person. */
  readonly person?: string;
  /** Set for a stub, and for children who are folded away. */
  readonly family?: string;
  /** Set for a stub: what opening it adds to the view. */
  readonly opens?: string;
  /** Set for a stub that stands for someone's parents. */
  readonly child?: string;
  /** Set for a stub that stands for someone's children. */
  readonly parent?: string;
  readonly line?: number;
  readonly label?: string;
  readonly relationship?: string;
  /** True if they have parents that this view has no room for, because they are here as a partner. */
  readonly hasParentsElsewhere?: boolean;
  /** family-chart puts partners on the right of a man. Everyone counts as one, so that the page need not know. */
  readonly gender: "M";
}

interface TreeNode {
  readonly id: string;
  readonly data: TreeCard;
  readonly rels: { parents: string[]; spouses: string[]; children: string[] };
}

interface TreeView {
  /** The person at the centre comes first. */
  readonly nodes: readonly TreeNode[];
  /** How often each person is in the view. */
  readonly counts: ReadonlyMap<string, number>;
}

interface TreeIndex {
  readonly people: ReadonlyMap<string, TreePerson>;
  readonly families: ReadonlyMap<string, TreeFamily>;
  /** The families each person grew up in, starting with the one to show above them. */
  readonly asChild: ReadonlyMap<string, readonly TreeFamily[]>;
  readonly asPartner: ReadonlyMap<string, readonly TreeFamily[]>;
}

function createTreeIndex(data: TreeData): TreeIndex {
  const asChild = new Map<string, TreeFamily[]>();
  const asPartner = new Map<string, TreeFamily[]>();
  const add = (map: Map<string, TreeFamily[]>, id: string, family: TreeFamily): void => {
    map.set(id, [...map.get(id) ?? [], family]);
  };
  for (const family of data.families) {
    family.children.forEach(child => add(asChild, child.id, family));
    family.partners.forEach(partner => add(asPartner, partner, family));
  }

  // The tree has room for one set of parents. Birth comes first, then adoption, then step and foster families.
  const rank = (family: TreeFamily, child: string): number => {
    const relationship = family.children.find(entry => entry.id === child)!.relationship;
    return relationship === undefined ? 0 : relationship === "adopted" ? 1 : 2;
  };
  asChild.forEach((families, child) => families.sort((first, second) => rank(first, child) - rank(second, child)));
  return {
    people: new Map(data.people.map(person => [person.id, person])),
    families: new Map(data.families.map(family => [family.id, family])),
    asChild,
    asPartner,
  };
}

function createTreeView(index: TreeIndex, lineNames: readonly string[], options: TreeViewOptions): TreeView {
  const nodes: TreeNode[] = [];
  const usedIds = new Map<string, number>();
  const counts = new Map<string, number>();

  // Each appearance has an ID of its own. The first keeps the person's, so that their card moves from view to view.
  function addNode(wantedId: string, card: Omit<TreeCard, "gender">): TreeNode {
    const uses = (usedIds.get(wantedId) ?? 0) + 1;
    usedIds.set(wantedId, uses);
    const node: TreeNode = { id: uses === 1 ? wantedId : `${wantedId}~${uses}`, data: { ...card, gender: "M" }, rels: { parents: [], spouses: [], children: [] } };
    nodes.push(node);
    return node;
  }

  function addPerson(id: string, details: Partial<TreeCard> = {}): TreeNode {
    counts.set(id, (counts.get(id) ?? 0) + 1);
    return addNode(id, { kind: "person", person: id, line: index.people.get(id)!.line, ...details });
  }

  function isInView(id: string): boolean {
    const { branches } = index.people.get(id)!;
    return options.side === null || branches.some(branch => branch === options.side || options.open.has(String(branch)));
  }

  function addParents(child: TreeNode, id: string, depth: number): void {
    const family = index.asChild.get(id)?.[0];
    if (family === undefined || family.partners.length === 0) {
      return;
    }

    const line = family.partners.map(partner => index.people.get(partner)!.line).find(number => number !== undefined);
    if (depth >= options.up && !options.open.has(family.id)) {
      const label = family.partners.length === 1 ? "Parent" : "Parents";
      join(addNode(`stub-${family.id}`, { kind: "stub", family: family.id, opens: family.id, child: id, line, label }), child);
      return;
    }

    if (!family.partners.some(isInView) && !options.open.has(family.id)) {
      const stub = addNode(`stub-${family.id}`, { kind: "stub", family: family.id, opens: String(line ?? family.id), line, label: line === undefined ? "More relatives" : lineNames[line - 1] });
      join(stub, child);
      return;
    }

    for (const partner of family.partners) {
      const parent = addPerson(partner);
      join(parent, child);
      addParents(parent, partner, depth + 1);
    }
  }

  function join(parent: TreeNode, child: TreeNode): void {
    parent.rels.children.push(child.id);
    child.rels.parents.push(parent.id);
  }

  function addFamilies(node: TreeNode, id: string, depth: number): void {
    const shownChildren = new Set<string>();
    for (const family of index.asPartner.get(id) ?? []) {
      const partnerId = family.partners.find(partner => partner !== id);
      const partner = partnerId === undefined ? null : addPerson(partnerId, { hasParentsElsewhere: index.asChild.has(partnerId) });
      if (partner !== null) {
        node.rels.spouses.push(partner.id);
        partner.rels.spouses.push(node.id);
      }

      // Someone's own child and their partner's stepchild can be the same person, in two of their families.
      const children = family.children.filter(child => !shownChildren.has(child.id)
        && !(index.asChild.get(child.id)![0] !== family && index.asChild.get(child.id)![0].partners.includes(id)));
      children.forEach(child => shownChildren.add(child.id));
      if (children.length === 0) {
        continue;
      }

      if (depth >= options.down && !options.open.has(family.id)) {
        const line = children.map(child => index.people.get(child.id)!.line).find(number => number !== undefined);
        const label = children.length === 1 ? "Child" : "Children";
        joinToBoth(addNode(`children-${family.id}`, { kind: "stub", family: family.id, opens: family.id, parent: id, line, label }));
        continue;
      }

      const shown = options.unfolded.has(family.id) ? children : foldChildren(children);
      for (const child of shown) {
        const childNode = addPerson(child.id, { relationship: child.relationship });
        joinToBoth(childNode);
        addFamilies(childNode, child.id, depth + 1);
      }

      if (shown.length < children.length) {
        joinToBoth(addNode(`more-${family.id}`, { kind: "more", family: family.id, label: `${children.length - shown.length} more children` }));
      }

      function joinToBoth(child: TreeNode): void {
        join(node, child);
        if (partner !== null) {
          join(partner, child);
        }
      }
    }
  }

  /** Prefers children with families of their own, because more of the tree follows from them. They stay in order of birth. */
  function foldChildren(children: readonly TreeRelative[]): readonly TreeRelative[] {
    if (children.length <= options.mostChildren + 1) {
      return children;
    }

    const rank = (child: TreeRelative): number => child.id === options.keep ? 0
      : (index.asPartner.get(child.id) ?? []).some(family => family.children.length > 0) ? 1 : 2;
    const chosen = new Set([...children].sort((first, second) => rank(first) - rank(second)).slice(0, options.mostChildren));
    return children.filter(child => chosen.has(child));
  }

  const centre = addPerson(options.person);
  addParents(centre, options.person, 0);
  addFamilies(centre, options.person, 0);
  return { nodes, counts };
}
