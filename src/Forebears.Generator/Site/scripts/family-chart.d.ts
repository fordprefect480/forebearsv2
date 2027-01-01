// Only the parts of family-chart 0.9.0 and D3 that the tree uses. The libraries themselves are in assets/family-chart.

/** One card in family-chart's layout. */
interface F3Card {
  readonly tid: string;
  readonly data: TreeNode;
  readonly x: number;
  readonly y: number;
  readonly spouses?: readonly F3Card[];
}

interface F3Link {
  /** For a child, the points from the child up to the couple. */
  readonly d: readonly (readonly [number, number])[];
  readonly spouse?: boolean;
  readonly is_ancestry?: boolean;
  readonly source: F3Card | readonly F3Card[];
  readonly target: F3Card | readonly F3Card[];
}

declare namespace f3 {
  interface CardHtml {
    setCardInnerHtmlCreator(create: (card: F3Card) => string): this;
    setOnCardClick(action: (event: Event, card: F3Card) => void): this;
    setOnCardUpdate(action: (this: HTMLElement, card: F3Card) => void): this;
  }

  interface Chart {
    readonly svg: SVGElement;
    readonly store: { getTree(): { readonly data: readonly F3Card[] } };
    setSingleParentEmptyCard(isShown: boolean): this;
    setCardXSpacing(pixels: number): this;
    setCardYSpacing(pixels: number): this;
    setCardHtml(): CardHtml;
    setAfterUpdate(action: (options: { transition_time: number }) => void): this;
    updateData(nodes: readonly TreeNode[]): this;
    updateMainId(id: string): this;
    updateTree(options: { initial: boolean; tree_position: "inherit"; transition_time: number }): this;
  }

  function createChart(container: HTMLElement, nodes: readonly TreeNode[]): Chart;
}

declare namespace d3 {
  interface Selection {
    selectAll(selector: string): Selection;
    filter(test: (link: F3Link) => boolean): Selection;
    each(action: (link: F3Link) => void): Selection;
    classed(name: string, test: (link: F3Link) => boolean): Selection;
    transition(name?: string): Selection;
    duration(milliseconds: number): Selection;
    style(name: string, value: string | number): Selection;
    attr(name: string, value: (link: F3Link) => string): Selection;
    on(type: string, listener: null): Selection;
    call<Options extends unknown[]>(action: (selection: Selection, ...options: Options) => void, ...options: Options): Selection;
    interrupt(): Selection;
  }

  interface Transform {
    readonly k: number;
    readonly x: number;
    readonly y: number;
    translate(x: number, y: number): Transform;
    scale(k: number): Transform;
  }

  interface Zoom {
    transform(selection: Selection, transform: Transform): void;
    scaleBy(selection: Selection, amount: number): void;
    translateBy(selection: Selection, x: number, y: number): void;
    constrain(limit: (transform: Transform) => Transform): Zoom;
    on(type: string, listener: (event: { readonly sourceEvent: Event | null }) => void): Zoom;
    scaleExtent(extent: readonly [number, number]): Zoom;
    filter(test: (event: MouseEvent | TouchEvent | WheelEvent) => boolean): Zoom;
  }

  interface Line {
    (points: readonly (readonly [number, number])[]): string;
    curve(type: unknown): Line;
  }

  const zoomIdentity: Transform;
  const curveBasis: unknown;
  function line(): Line;
  function select(element: Element): Selection;
  function zoomTransform(element: Element): Transform;
}
