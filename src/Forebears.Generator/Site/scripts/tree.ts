// Runs the tree page. tree-view.ts chooses who is in view, and family-chart places and moves the cards.

(() => {
  const mostGenerations = 12;
  const moveDuration = 600;
  const closestZoom = 2;
  /** Any further, and stubs would be too small to tap. */
  const furthestZoom = 0.4;
  /** Any smaller, and the text on the cards would be hard to read. Readers can still zoom out. */
  const smallestStart = 0.85;

  const container = document.getElementById("tree")!;
  const personPanel = document.getElementById("tree-person")!;
  const announcement = document.getElementById("tree-announcement")!;
  const repeatsNote = document.getElementById("tree-repeats")!;
  const startButton = document.getElementById("tree-start") as HTMLButtonElement;
  const unknownNotice = document.getElementById("tree-unknown")!;

  refreshMe(treeData.people);
  const index = createTreeIndex(treeData);
  const movesLess = matchMedia("(prefers-reduced-motion: reduce)");
  const isSmallScreen = matchMedia("(max-width: 47.99rem)");

  // Sizes follow the reader's own text size.
  const scale = parseFloat(getComputedStyle(document.documentElement).fontSize) / 16;
  const cardWidth = 208 * scale;
  const cardHeight = 88 * scale;
  const columnGap = 18 * scale;
  const rowGap = 54 * scale;
  const edge = 20 * scale;

  interface View {
    readonly person: string;
    readonly up: number;
    readonly down: number;
    readonly open: ReadonlySet<string>;
    readonly unfolded: ReadonlySet<string>;
  }

  function findStart(): string {
    const me = readMe();
    const side = findChosenSide();
    return me !== null && index.people.has(me) ? me : side === null ? treeData.start : treeData.startsByLine[side - 1];
  }

  function countUsualGenerations(): number {
    return isSmallScreen.matches ? 2 : 3;
  }

  /** The whole view is in the address, so that Back works and relatives can share it. Their own side still applies. */
  function readAddress(): URLSearchParams {
    return new URLSearchParams(location.hash.slice(1));
  }

  function readView(): View {
    const address = readAddress();
    const person = address.get("person");
    const readCount = (name: string): number => {
      const count = Number.parseInt(address.get(name) ?? "", 10);
      return Number.isNaN(count) ? countUsualGenerations() : Math.min(mostGenerations, Math.max(0, count));
    };
    const readSet = (name: string): Set<string> => new Set((address.get(name) ?? "").split(",").filter(entry => entry.length > 0));
    return {
      person: person !== null && index.people.has(person) ? person : findStart(),
      up: readCount("up"),
      down: readCount("down"),
      open: readSet("open"),
      unfolded: readSet("all"),
    };
  }

  function goTo(change: Partial<View>): void {
    const view = { ...readView(), ...change };
    const address = new URLSearchParams({ person: view.person });
    if (view.up !== countUsualGenerations()) {
      address.set("up", String(view.up));
    }

    if (view.down !== countUsualGenerations()) {
      address.set("down", String(view.down));
    }

    if (view.open.size > 0) {
      address.set("open", [...view.open].join(","));
    }

    if (view.unfolded.size > 0) {
      address.set("all", [...view.unfolded].join(","));
    }

    location.hash = address.toString();
  }

  function createElement(tag: string, className: string, ...content: (string | Node)[]): HTMLElement {
    const element = document.createElement(tag);
    element.className = className;
    element.append(...content);
    return element;
  }

  function createButton(className: string, text: string, action: () => void): HTMLElement {
    const button = createElement("button", className, text);
    button.setAttribute("type", "button");
    button.addEventListener("click", action);
    return button;
  }

  function capitalise(text: string): string {
    return text.charAt(0).toUpperCase() + text.slice(1);
  }

  let counts: ReadonlyMap<string, number> = new Map();

  /** Shortens middle names and the line below the name if there is no room for them. */
  function fitWords(card: HTMLElement): void {
    const shorten = (selector: string, change: (words: HTMLElement) => string): void => {
      const words = card.querySelector<HTMLElement>(selector);
      if (words !== null && words.scrollWidth > words.clientWidth) {
        words.textContent = change(words);
      }
    };
    shorten(".tree-given", words => shortenMiddleNames(words.textContent!));
    shorten(".tree-facts", words => words.dataset.short ?? words.textContent!);
  }

  function fillCard(card: HTMLElement, { data }: TreeNode): void {
    const line = findLineClass(data.line);
    card.tabIndex = -1;
    card.setAttribute("role", "button");
    if (data.kind !== "person") {
      card.className = `card tree-card ${data.kind === "stub" ? "tree-stub" : "tree-more"}${data.parent === undefined ? "" : " tree-stub-down"} ${line}`;
      card.append(createElement("span", "tree-stub-label", data.label!));
      // Someone may have children with several partners, so both are named.
      const relatives = data.child !== undefined ? [data.child] : data.parent !== undefined ? index.families.get(data.family!)!.partners : null;
      card.setAttribute("aria-label", relatives !== null ? `Show the ${data.label!.toLowerCase()} of ${relatives.map(id => index.people.get(id)!.name).join(" and ")}` : data.kind === "stub" ? `${data.label}: show these relatives` : `Show ${data.label}`);
      return;
    }

    const person = index.people.get(data.person!)!;
    const isCentre = data.person === shownPerson;
    const count = counts.get(person.id)!;
    const lineName = person.line === undefined ? null : treeData.lineNames[person.line - 1];
    const relationship = data.relationship === undefined ? null : capitalise(data.relationship);
    card.className = `card tree-card ${line}${isCentre ? " tree-centre" : ""}${data.hasParentsElsewhere ? " has-parents" : ""}`;
    if (person.portrait !== undefined) {
      const photo = document.createElement("img");
      photo.src = `../media/${person.portrait}`;
      photo.alt = "";
      photo.draggable = false;
      // Every card is drawn again for each view, and the photos would otherwise flicker.
      photo.decoding = "sync";
      card.classList.add("has-photo");
      card.append(photo);
    }

    const { given, surname } = splitCardName(person.name, person.surname);
    const name = createElement("b", "");
    card.append(name);
    if (given !== "") {
      name.append(createElement("span", "tree-given", given));
    }

    if (surname !== "") {
      name.append(createElement("span", "tree-surname", surname));
    }

    // The panel below the tree says when dates are not known. On every card it would be clutter.
    const dates = person.hasNoDates ? undefined : person.dates;
    const facts = dates ?? relationship;
    if (facts !== null) {
      const words = createElement("span", "tree-facts", facts);
      const short = dates !== undefined ? person.shortDates : data.shortRelationship === undefined ? undefined : capitalise(data.shortRelationship);
      if (short !== undefined) {
        words.dataset.short = short;
      }

      card.append(words);
    }

    fitWords(card);

    if (count > 1) {
      card.append(createElement("span", "tree-count", `×${count}`));
    }

    if (isCentre) {
      card.setAttribute("aria-current", "true");
    }

    card.title = person.name;
    card.setAttribute("aria-label", [
      person.name,
      // Some screen readers skip a dash.
      dates?.replace(/ ?– ?/, " to "),
      relationship,
      lineName,
      count > 1 ? `shown ${count} times` : null,
      data.hasParentsElsewhere ? "has parents who are not shown" : null,
    ].filter(part => part !== null && part !== undefined).join(", "));
  }

  /** The card that the keyboard should be on once the next view is drawn, because drawing replaces every card. */
  let focusNext: string | null = null;
  const nearestAdded = "nearest-added";
  /** True while a new view is being drawn, which already moves the right card into sight. */
  let isDrawing = false;

  function choose({ data }: TreeNode): void {
    const view = readView();
    const hasFocus = container.contains(document.activeElement);
    if (data.kind === "stub") {
      focusNext = hasFocus ? nearestAdded : null;
      goTo({ open: new Set([...view.open, data.opens!]) });
    } else if (data.kind === "more") {
      focusNext = hasFocus ? nearestAdded : null;
      goTo({ unfolded: new Set([...view.unfolded, data.family!]) });
    } else if (data.person !== view.person) {
      focusNext = hasFocus ? data.person! : null;
      // Only a link can hide everyone younger, and it means the person it opens on.
      goTo({ person: data.person!, down: view.down === 0 ? countUsualGenerations() : view.down });
    } else if (personPanel.hidden) {
      openPanel();
    }
  }

  function openPanel(): void {
    personPanel.hidden = false;
    container.classList.remove("panel-closed");
  }

  function hidePanel(): void {
    personPanel.hidden = true;
    container.classList.add("panel-closed");
  }

  /** Gives the whole tree to the reader, until they choose someone. */
  function closePanel(): void {
    hidePanel();
    findCard(chart.store.getTree().data[0].data.id)?.focus({ preventScroll: true });
  }

  let shownPerson = "";
  let shownCards: ReadonlySet<string> = new Set();
  /** True once the reader has dragged or zoomed. Their zoom is then kept from person to person. */
  let hasMoved = false;
  let previousPerson: string | null = null;

  function chooseNodes(): TreeView {
    const view = readView();
    return createTreeView(index, treeData.lineNames, {
      ...view,
      side: findChosenSide(),
      mostChildren: isSmallScreen.matches ? 3 : 5,
      keep: previousPerson,
    });
  }

  const chart = f3.createChart(container, chooseNodes().nodes);
  chart.setSingleParentEmptyCard(false).setCardXSpacing(cardWidth + columnGap);
  chart.setAfterUpdate(options => separateMarriages(chart.svg, chart.store.getTree().data, cardHeight, options.transition_time));
  chart.setCardHtml()
    .setCardInnerHtmlCreator(() => "")
    .setOnCardClick((_, card) => choose(card.data))
    .setOnCardUpdate(function (this: HTMLElement, card) {
      const element = this.querySelector<HTMLElement>(".card")!;
      fillCard(element, card.data);
      element.dataset.id = card.data.id;
    });

  const canvas = container.querySelector<HTMLElement & { __zoomObj: d3.Zoom }>("#f3Canvas")!;
  const zoom = canvas.__zoomObj;
  const surface = d3.select(canvas);

  // Someone scrolling down the page should not get stuck in the tree, so the wheel zooms only once they have used it.
  let wheelZooms = false;
  addEventListener("pointerdown", event => { wheelZooms = event.target instanceof Node && container.contains(event.target); });
  zoom.scaleExtent([furthestZoom, closestZoom]).filter(event => event.type === "wheel" ? event.ctrlKey || wheelZooms : !event.ctrlKey && !(event as MouseEvent).button);
  surface.on("dblclick.zoom", null);
  zoom.on("zoom.reader", event => {
    if (event.sourceEvent !== null) {
      noteMove();
    }
  });

  // However far the tree is dragged, the middle of at least one card stays in sight.
  zoom.constrain(transform => {
    const findShift = (position: number, space: number): number => Math.min(space, Math.max(0, position)) - position;
    const [nearest] = chart.store.getTree().data
      .map(card => ({ x: findShift(transform.x + card.x * transform.k, canvas.clientWidth), y: findShift(transform.y + card.y * transform.k, canvas.clientHeight) }))
      .sort((first, second) => Math.hypot(first.x, first.y) - Math.hypot(second.x, second.y));
    return d3.zoomIdentity.translate(transform.x + nearest.x, transform.y + nearest.y).scale(transform.k);
  });

  function noteMove(): void {
    hasMoved = true;
    updateStartButton();
  }

  /** Moves the whole tree, which takes the same time as the cards. */
  function moveTo(transform: d3.Transform, duration: number): void {
    (duration > 0 ? surface.transition().duration(duration) : surface.interrupt()).call(zoom.transform, transform);
  }

  function findDuration(): number {
    return movesLess.matches ? 0 : moveDuration;
  }

  /** Where the panel about the person is, measured from the corner of the tree. Null if the reader has closed it. */
  function findPanel(): { readonly top: number; readonly bottom: number; readonly left: number; readonly right: number } | null {
    const { offsetTop: top, offsetLeft: left, offsetWidth, offsetHeight } = personPanel;
    return personPanel.hidden ? null : { top, left, right: left + offsetWidth, bottom: top + offsetHeight };
  }

  /** Puts the person in the middle from side to side, and as many generations as possible in view from top to bottom. */
  function centreView(duration: number): void {
    const cards = chart.store.getTree().data;
    const { clientWidth: width, clientHeight: height } = canvas;
    const centre = cards[0];
    const top = Math.min(...cards.map(card => card.y));
    const bottom = Math.max(...cards.map(card => card.y));
    const partner = centre.spouses?.[0];
    const pairWidth = 2 * cardWidth + columnGap;
    // On a phone, someone and their partner only just fit side by side.
    const showsPair = isSmallScreen.matches && partner !== undefined;
    const largestStart = showsPair ? Math.min(1, width / pairWidth) : 1;
    const fitInto = (space: number): number => hasMoved ? d3.zoomTransform(canvas).k : Math.max(smallestStart, Math.min(largestStart, space / (bottom - top + cardHeight)));
    // The panel lies over the left of the tree, or the whole width of a phone. The tree goes beside it, or above it.
    const panel = findPanel();
    const isBesidePanel = panel !== null && width - panel.right > cardWidth + 2 * edge;
    const clearFrom = isBesidePanel ? panel.right : 0;
    const below = panel !== null && !isBesidePanel ? height - panel.top + edge / 2 : edge;
    const space = height - edge - below;
    const size = fitInto(space);
    const room = Math.max(0, (space / size - cardHeight) / 2);
    const middle = Math.min(centre.y + room, Math.max(centre.y - room, (top + bottom) / 2));
    const left = Math.min(...cards.map(card => card.x));
    const right = Math.max(...cards.map(card => card.x));
    const fitsBesidePanel = clearFrom > 0 && (right - left + cardWidth) * size <= width - clearFrom - 2 * edge;
    const across = fitsBesidePanel ? (left + right) / 2
      : showsPair && pairWidth * size <= width + 1 ? (centre.x + partner.x) / 2
      : centre.x;
    moveTo(d3.zoomIdentity.translate((clearFrom + width) / 2 - across * size, edge + space / 2 - middle * size).scale(size), duration);
  }

  function showPerson(person: TreePerson): void {
    const me = readMe();
    const { given, surname } = splitCardName(person.name, person.surname);
    const heading = createElement("h2", "", ...[["given", given], ["surname", surname]]
      .filter(([, text]) => text !== "")
      .map(([part, text]) => createElement("span", `tree-person-${part}`, text)));
    heading.setAttribute("aria-label", person.name);
    const words = createElement("div", "tree-person-words", heading);
    if (person.dates !== undefined) {
      words.append(createElement("p", "", person.dates));
    }

    const otherParents = (index.asChild.get(person.id) ?? []).slice(1)
      .map(family => family.partners.map(partner => index.people.get(partner)!.name).join(" and "));
    // These go below the photo, because beside it there is only room for a name.
    const notes: HTMLElement[] = [];
    // Their page also names the ancestors they share.
    const kinship = me === null ? null : findRelationship(treeData, me, person.id);
    if (kinship !== null) {
      notes.push(createElement("p", "tree-person-kinship", `Your ${kinship.words}`));
    }

    if (person.summary !== undefined) {
      notes.push(createElement("p", "tree-person-summary", person.summary));
    }

    if (otherParents.length > 0) {
      notes.push(createElement("p", "", `Also a child in the family of ${otherParents.join(", and of ")}.`));
    }

    const pageLink = createElement("a", "button tree-person-open", "Open") as HTMLAnchorElement;
    pageLink.setAttribute("aria-label", `Open the page of ${person.name}`);
    pageLink.href = `../${person.page}`;
    const buttons = createElement("div", "buttons", pageLink);
    if (me === person.id) {
      notes.push(createElement("p", "", "Each person’s page now says how they are related to you. Only this browser knows who you are."));
    }

    if (me === null || !index.people.has(me)) {
      // Only people who have died have dates, even if it is only to say that they are not known.
      if (person.dates === undefined) {
        buttons.append(createButton("quiet-button", "This is me", () => changeMe(person)));
      }
    } else if (me === person.id) {
      buttons.append(createButton("quiet-button", "This is not me", () => changeMe(null)));
    }

    personPanel.className = `tree-person ${findLineClass(person.line)}`;
    personPanel.replaceChildren();
    if (person.portrait !== undefined) {
      const photo = document.createElement("img");
      photo.src = `../media/${person.portrait}`;
      photo.alt = "";
      const photoLink = createElement("a", "tree-person-photo", photo) as HTMLAnchorElement;
      photoLink.href = pageLink.href;
      // The button beside it is the same link, so keyboards and screen readers skip this one.
      photoLink.tabIndex = -1;
      photoLink.setAttribute("aria-hidden", "true");
      personPanel.append(photoLink);
    }

    const closeButton = createButton("tree-person-close", "", closePanel);
    closeButton.setAttribute("aria-label", "Close details");
    personPanel.append(words);
    if (notes.length > 0) {
      personPanel.append(createElement("div", "tree-person-notes", ...notes));
    }

    personPanel.append(buttons, closeButton);
  }

  function changeMe(me: TreePerson | null): void {
    if (!chooseMe(me)) {
      announcement.textContent = "This browser would not remember that.";
      return;
    }

    announcement.textContent = me === null ? "Forgotten." : "Each person’s page will now say how they are related to you.";
    // The button that was used has gone.
    personPanel.querySelector<HTMLElement>("a.button")?.focus({ preventScroll: true });
  }

  function updateStartButton(): void {
    const view = readView();
    const usual = countUsualGenerations();
    startButton.disabled = !hasMoved && view.person === findStart() && view.up === usual && view.down === usual && view.open.size === 0 && view.unfolded.size === 0;
  }

  /** Returns the people who have joined the view, if it is still centred on the same person. */
  function show(duration: number, recentres = false): readonly F3Card[] | null {
    const hadFocus = document.activeElement !== null && document.activeElement !== document.body;
    const view = readView();
    const keepsPlace = !recentres && view.person === shownPerson;
    // There is no layout before the first view.
    const lastCentre = keepsPlace ? chart.store.getTree().data[0] : null;
    const lastCards = shownCards;
    if (view.person !== shownPerson) {
      previousPerson = shownPerson === "" ? null : shownPerson;
      shownPerson = view.person;
      // A link can open the tree without the panel.
      if (readAddress().get("details") === "closed") {
        hidePanel();
      } else {
        openPanel();
      }
    }

    const chosen = chooseNodes();
    counts = chosen.counts;
    // Each marriage has a line of its own between the rows, so someone with many needs more room.
    const mostMarriages = Math.max(...chosen.nodes.map(node => node.rels.spouses.length));
    chart.setCardYSpacing(cardHeight + rowGap + Math.max(0, mostMarriages - 2) * 16 * scale);
    chart.updateData(chosen.nodes).updateMainId(chosen.nodes[0].id)
      .updateTree({ initial: false, tree_position: "inherit", transition_time: duration });
    const linkedPerson = readAddress().get("person");
    unknownNotice.hidden = linkedPerson === null || index.people.has(linkedPerson);
    showPerson(index.people.get(view.person)!);
    const cards = chart.store.getTree().data;
    shownCards = new Set(cards.map(card => card.data.id));
    const added = cards.filter(card => card.data.data.kind === "person" && !lastCards.has(card.data.id));
    let nearest: F3Card | undefined;
    if (lastCentre !== null) {
      nearest = revealCards(added, lastCentre, duration);
    } else {
      centreView(duration);
    }

    updateStartButton();
    repeatsNote.hidden = ![...chosen.counts.values()].some(count => count > 1);

    const centreCard = findCard(chosen.nodes[0].id)!;
    centreCard.tabIndex = 0;
    restoreFocus(hadFocus, centreCard, nearest);
    return keepsPlace ? added : null;
  }

  /** @param nearest The nearest of the people who were added, if any were. */
  function restoreFocus(hadFocus: boolean, centreCard: HTMLElement, nearest: F3Card | undefined): void {
    // Drawing may also have removed or hidden whatever the keyboard was on, such as when someone goes back.
    const focused = document.activeElement;
    const focusedCard = focused?.closest<HTMLElement>(".tree-card") ?? null;
    const lostFocus = hadFocus && (focused === document.body || focused?.closest("[hidden]") !== null
      || (focusedCard !== null && !findCards().includes(focusedCard)));
    if (focusNext !== null || lostFocus) {
      const wanted = focusNext === nearestAdded || focusNext === null ? nearest?.data.id : focusNext;
      isDrawing = true;
      (wanted === undefined ? centreCard : findCard(wanted) ?? centreCard).focus({ preventScroll: true });
      isDrawing = false;
      focusNext = null;
    }
  }

  /** Keeps the tree still, and moves it only as far as it takes to see the nearest of the people who were added. */
  function revealCards(added: readonly F3Card[], lastCentre: F3Card, duration: number): F3Card | undefined {
    const last = d3.zoomTransform(canvas);
    const centre = chart.store.getTree().data[0];
    const still = d3.zoomIdentity.translate(last.x + (lastCentre.x - centre.x) * last.k, last.y + (lastCentre.y - centre.y) * last.k).scale(last.k);
    const middleX = (canvas.clientWidth / 2 - still.x) / still.k;
    const middleY = (canvas.clientHeight / 2 - still.y) / still.k;
    const measure = (card: F3Card): number => Math.hypot(card.x - middleX, card.y - middleY);
    const [nearest] = [...added].sort((first, second) => measure(first) - measure(second));
    moveTo(nearest === undefined ? still : shiftIntoView(still, nearest), duration);
    return nearest;
  }

  function findCards(): HTMLElement[] {
    // Cards that are fading out stay in the page for a moment.
    const shown = new Set(chart.store.getTree().data.map(card => card.data.id));
    return [...container.querySelectorAll<HTMLElement>(".tree-card")].filter(card => shown.has(card.dataset.id!));
  }

  function findCard(id: string): HTMLElement | undefined {
    return findCards().find(card => card.dataset.id === id);
  }

  /** Finds the nearest card in the direction of an arrow key. Rows matter more than columns. */
  function findNeighbour(from: F3Card, key: string): F3Card | undefined {
    const isVertical = key === "ArrowUp" || key === "ArrowDown";
    const direction = key === "ArrowUp" || key === "ArrowLeft" ? -1 : 1;
    const inDirection = chart.store.getTree().data.filter(card => isVertical
      ? (card.y - from.y) * direction > 1
      : Math.abs(card.y - from.y) < 1 && (card.x - from.x) * direction > 1);
    const isRelative = (card: F3Card): boolean => from.data.rels.parents.includes(card.data.id) || from.data.rels.children.includes(card.data.id);
    const measure = (card: F3Card): number => Math.abs(card.y - from.y) * 1000 + Math.abs(card.x - from.x) + (isVertical && !isRelative(card) ? 1e6 : 0);
    return [...inDirection].sort((first, second) => measure(first) - measure(second))[0];
  }

  container.addEventListener("keydown", event => {
    const card = event.target instanceof Element ? event.target.closest<HTMLElement>(".tree-card") : null;
    const placed = chart.store.getTree().data.find(candidate => candidate.data.id === card?.dataset.id);
    if (placed === undefined || event.altKey || event.ctrlKey || event.metaKey) {
      return;
    }

    if (event.key === "Enter" || event.key === " ") {
      event.preventDefault();
      choose(placed.data);
    } else if (/^Arrow/.test(event.key)) {
      event.preventDefault();
      const neighbour = findNeighbour(placed, event.key);
      if (neighbour !== undefined) {
        findCard(neighbour.data.id)?.focus({ preventScroll: true });
      }
    }
  });

  container.addEventListener("focusin", event => {
    const card = event.target instanceof Element ? event.target.closest<HTMLElement>(".tree-card") : null;
    if (card !== null) {
      container.querySelectorAll<HTMLElement>(".tree-card[tabindex='0']").forEach(other => { other.tabIndex = -1; });
      card.tabIndex = 0;
      const placed = chart.store.getTree().data.find(candidate => candidate.data.id === card.dataset.id);
      if (!isDrawing && placed !== undefined && card.matches(":focus-visible")) {
        bringIntoView(placed);
      }
    }
  });

  function bringIntoView(card: F3Card): void {
    const transform = d3.zoomTransform(canvas);
    const shifted = shiftIntoView(transform, card);
    if (shifted.x !== transform.x || shifted.y !== transform.y) {
      moveTo(shifted, movesLess.matches ? 0 : 200);
    }
  }

  function shiftIntoView(transform: d3.Transform, card: F3Card): d3.Transform {
    const findShift = (position: number, offset: number, cardSize: number, from: number, to: number): number => {
      const start = offset + (position - cardSize / 2) * transform.k;
      const end = offset + (position + cardSize / 2) * transform.k;
      return start < from ? from - start : end > to ? to - end : 0;
    };
    let x = transform.x + findShift(card.x, transform.x, cardWidth, edge, canvas.clientWidth - edge);
    let y = transform.y + findShift(card.y, transform.y, cardHeight, edge, canvas.clientHeight - edge);
    const panel = findPanel();
    const left = x + (card.x - cardWidth / 2) * transform.k;
    const right = left + cardWidth * transform.k;
    const top = y + (card.y - cardHeight / 2) * transform.k;
    const bottom = top + cardHeight * transform.k;
    if (panel !== null && left < panel.right && right > panel.left && top < panel.bottom && bottom > panel.top) {
      // Out from under the panel: beside it if there is room, or else above it.
      const across = panel.right + edge / 2 - left;
      if (right + across <= canvas.clientWidth) {
        x += across;
      } else {
        y -= bottom - panel.top + edge / 2;
      }
    }

    return d3.zoomIdentity.translate(x, y).scale(transform.k);
  }

  function zoomBy(amount: number): void {
    surface.transition().duration(movesLess.matches ? 0 : 200).call(zoom.scaleBy, amount);
    noteMove();
  }

  document.getElementById("tree-zoom-in")!.addEventListener("click", () => zoomBy(1.3));
  document.getElementById("tree-zoom-out")!.addEventListener("click", () => zoomBy(1 / 1.3));
  startButton.addEventListener("click", () => {
    hasMoved = false;
    // The button is about to be turned off, so a keyboard must not be left on it.
    focusNext = findStart();
    const lastAddress = location.hash;
    goTo({ person: findStart(), up: countUsualGenerations(), down: countUsualGenerations(), open: new Set(), unfolded: new Set() });
    returnsToStart = location.hash !== lastAddress;
    if (!returnsToStart) {
      show(findDuration(), true);
    }
  });

  /** Set between "Back to start" and the change of address that it causes, so that the view is centred again. */
  let returnsToStart = false;

  addEventListener("hashchange", () => {
    const added = show(findDuration(), returnsToStart);
    returnsToStart = false;
    const names = [...new Set((added ?? []).map(card => index.people.get(card.data.data.person!)!.name))];
    announcement.textContent = added === null ? `${index.people.get(shownPerson)!.name} is at the centre of the tree.`
      : names.length === 0 ? "Fewer relatives are shown."
      : names.length > 4 ? `${names.length} relatives added.`
      : `Added: ${names.join(", ")}.`;
  });

  // The side may have changed with it. Whoever is at the centre stays there, even if they were only the usual start.
  addEventListener(meChangeEvent, () => {
    if (!readAddress().has("person")) {
      try {
        history.replaceState(history.state, "", `#person=${shownPerson}`);
      } catch {
        // Some browsers do not allow this for a page opened from a folder.
      }
    }

    show(findDuration());
  });

  // The side may have changed since the page was last shown.
  addEventListener("pageshow", event => {
    if (event.persisted) {
      show(0, true);
    }
  });

  let knownWidth = canvas.clientWidth;
  addEventListener("resize", () => {
    // Phones change the height whenever their address bar comes or goes.
    if (canvas.clientWidth !== knownWidth) {
      knownWidth = canvas.clientWidth;
      show(0, true);
    }
  });

  show(0, true);
  if (document.fonts.status !== "loaded") {
    // Words may be wider in the site's own typeface.
    document.fonts.ready.then(() => container.querySelectorAll<HTMLElement>(".tree-card").forEach(fitWords));
  }

  document.getElementById("tree-problem")!.remove();
})();
