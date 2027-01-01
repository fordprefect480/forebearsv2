// family-chart draws every line to a child at the same height, so those of someone who married twice run together and
// seem to join a child to the wrong parent. This gives each marriage a height of its own. The tests use the first part.

interface MarriageLines {
  /** Where the line leaves the couple, then where it meets each child. */
  readonly start: number;
  readonly children: readonly number[];
}

/** Counts where one marriage's line would cut across another's, if they run one above the other in this order. */
function countCrossings(lanes: readonly MarriageLines[]): number {
  const passes = (x: number, { start, children }: MarriageLines): boolean => x > Math.min(start, ...children) && x < Math.max(start, ...children);
  return lanes.reduce((total, upper, position) => total + lanes.slice(position + 1).reduce((sum, lower) =>
    sum + upper.children.filter(x => passes(x, lower)).length + (passes(lower.start, upper) ? 1 : 0), 0), 0);
}

function arrangeMarriages<Lines extends MarriageLines>(marriages: readonly Lines[]): readonly Lines[] {
  // Six already have 720 possible orders, so more than that keep the one they have.
  if (marriages.length > 6) {
    return marriages;
  }

  const findOrders = (list: readonly Lines[]): Lines[][] => list.length < 2 ? [[...list]]
    : list.flatMap((first, position) => findOrders(list.filter((_, other) => other !== position)).map(rest => [first, ...rest]));
  return findOrders(marriages).reduce((best, next) => countCrossings(next) < countCrossings(best) ? next : best);
}

/** Runs straight after family-chart has started to move its lines. */
function separateMarriages(svg: SVGElement, cards: readonly F3Card[], cardHeight: number, duration: number): void {
  // Lines from the last view are still fading out. Moving those as well would stop family-chart from removing them.
  const shown = new Set(cards);
  const links = d3.select(svg).selectAll(".links_view path.link").filter(link => !link.is_ancestry && shown.has(link.target as F3Card));
  const marriagesByPerson = new Map<string, Map<string, { start: number; children: number[]; links: F3Link[] }>>();
  links.each(link => {
    if (link.spouse) {
      return;
    }

    const [person, partner] = link.source as [F3Card, F3Card];
    const marriages = marriagesByPerson.get(person.tid) ?? new Map();
    marriagesByPerson.set(person.tid, marriages);
    const marriage = marriages.get(partner.tid) ?? { start: link.d[link.d.length - 1][0], children: [], links: [] };
    marriages.set(partner.tid, marriage);
    marriage.children.push((link.target as F3Card).x);
    marriage.links.push(link);
  });

  const heights = new Map<F3Link, number>();
  for (const marriages of marriagesByPerson.values()) {
    if (marriages.size > 1) {
      arrangeMarriages([...marriages.values()]).forEach((marriage, position) => marriage.links.forEach(link => {
        const top = link.d[link.d.length - 1][1] + cardHeight / 2;
        const bottom = link.d[0][1] - cardHeight / 2;
        heights.set(link, top + (bottom - top) * (position + 1) / (marriages.size + 1));
      }));
    }
  }

  // The name is that of family-chart's own transition, so this one takes its place and the lines still move with the cards.
  const draw = d3.line().curve(d3.curveBasis);
  links.filter(link => heights.has(link)).transition("path").duration(duration).style("opacity", 1)
    .attr("d", link => draw(link.d.map(([x, y], position) => [x, position > 0 && position < link.d.length - 1 ? heights.get(link)! : y])));
}
