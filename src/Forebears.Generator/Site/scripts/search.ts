// Runs the search page. It uses search-data.js, which the generator writes, and search-matching.ts.

declare const searchData: SearchData;

(() => {
  const mostShownAtOnce = 40;
  const form = document.getElementById("search-form") as HTMLFormElement;
  const searchBox = document.getElementById("search-box") as HTMLInputElement;
  const status = document.getElementById("search-status")!;
  const announcement = document.getElementById("search-announcement")!;
  const resultsArea = document.getElementById("search-results")!;
  let announcementTimer = 0;
  let showsCloseMatches = false;
  // Kept with the page in the browser's history, so that going back from a result shows the same list again.
  let includesOtherSides = history.state?.includesOtherSides === true;
  let showsAll = history.state?.showsAll === true;

  /** The number of the chosen side, or null for everyone. */
  function findChosenSide(): number | null {
    return Number(document.documentElement.dataset.side) || null;
  }

  function createElement(tag: string, className: string, ...content: (string | Node)[]): HTMLElement {
    const element = document.createElement(tag);
    element.className = className;
    element.append(...content);
    return element;
  }

  function createLink(page: string, text: string): HTMLAnchorElement {
    const link = document.createElement("a");
    link.href = `../${page}`;
    link.textContent = text;
    return link;
  }

  function createDetails(details: (string | Node | null | undefined)[]): HTMLElement {
    const shown = details.filter((detail): detail is string | Node => detail !== null && detail !== undefined);
    return createElement("div", "relative-details", ...shown.map(detail => typeof detail === "string" ? createElement("span", "", detail) : detail));
  }

  function createPersonItem(person: SearchPerson): HTMLElement {
    const otherName = findMatchingOtherName(person, searchBox.value, showsCloseMatches);
    const line = person.line === undefined || person.line === findChosenSide() ? null : createElement("span", `line-label line-${person.line}`, searchData.lineNames[person.line - 1]);
    const link = createLink(person.page, person.name);
    link.className = `person line-${person.line ?? "none"}`;
    return createElement("li", "", link,
      createDetails([otherName === null ? null : `Also known as ${otherName}`, person.dates, line]));
  }

  function createPlaceItem(place: SearchPlace): HTMLElement {
    return createElement("li", "", createLink(place.page, place.name), createDetails([place.within === undefined ? null : `In ${place.within}`]));
  }

  function showGroup<Item>(heading: string, results: Item[], createItem: (item: Item) => HTMLElement): void {
    if (results.length === 0) {
      return;
    }

    const items = results.slice(0, showsAll ? results.length : mostShownAtOnce).map(createItem);
    const section = createElement("section", "", createElement("h2", "", heading), createElement("ul", "relatives link-list", ...items));
    if (items.length < results.length) {
      section.append(createButton(`Show all ${results.length}`, () => {
        showsAll = true;
        rememberSearch();
        showResults();
        focusOnResult(heading, items.length);
      }));
    }

    resultsArea.append(section);
  }

  function createButton(text: string, action: () => void): HTMLElement {
    const button = createElement("button", "button", text);
    button.setAttribute("type", "button");
    button.addEventListener("click", action);
    return createElement("p", "more", button);
  }

  /** The button that was pressed is gone, so keyboard users continue from the first new result. */
  function focusOnResult(heading: string, position: number): void {
    const section = [...resultsArea.querySelectorAll("section")].find(candidate => candidate.querySelector("h2")?.textContent === heading);
    section?.querySelectorAll<HTMLElement>("li a")[position]?.focus();
  }

  function count(number: number, one: string, many: string): string {
    return `${number} ${number === 1 ? one : many}`;
  }

  function describe(results: SearchResults): string {
    const parts = [
      results.people.length > 0 ? count(results.people.length, "person", "people") : null,
      results.places.length > 0 ? count(results.places.length, "place", "places") : null,
    ].filter(part => part !== null);
    return parts.join(" and ");
  }

  function isSingle(results: SearchResults): boolean {
    return results.people.length + results.places.length === 1;
  }

  function showResults(): void {
    resultsArea.replaceChildren();
    const typedText = searchBox.value.trim();
    if (isTooShort(splitIntoWords(typedText))) {
      status.textContent = typedText.length === 0 ? "" : "Type at least two letters.";
      return;
    }

    const side = findChosenSide();
    const exactMatches = findMatches(searchData, typedText);
    showsCloseMatches = describe(exactMatches).length === 0;
    const everything = showsCloseMatches ? findCloseMatches(searchData, typedText) : exactMatches;
    const keep = (isWanted: (item: { branches: number[] }) => boolean): SearchResults =>
      ({ people: everything.people.filter(isWanted), places: everything.places.filter(isWanted) });
    const isOnSide = (item: { branches: number[] }): boolean => side === null || item.branches.includes(side);
    const results = keep(isOnSide);
    const others = keep(item => !isOnSide(item));

    const found = describe(results);
    const foundElsewhere = describe(others);
    const place = side === null ? "" : ` in the ${searchData.lineNames[side - 1]}`;
    status.textContent = found.length > 0 && showsCloseMatches ? `Nothing found for “${typedText}”, but ${isSingle(results) ? "this is" : "these are"} close.`
      : found.length > 0 ? `Found ${found}${place}.`
      : foundElsewhere.length > 0 ? `Nothing found for “${typedText}”${place}.`
      : `Nothing found for “${typedText}”. Check the spelling, or type only part of the name.`;
    showGroup("People", results.people, createPersonItem);
    showGroup("Places", results.places, createPlaceItem);

    if (foundElsewhere.length === 0) {
      if (found.length === 0) {
        resultsArea.append(createElement("p", "more", createLink("surnames/index.html", "Look through the list of surnames")));
      }
      return;
    }

    const headings = { people: "People in other parts of the family", places: "Places in other parts of the family" };
    if (includesOtherSides) {
      showGroup(headings.people, others.people, createPersonItem);
      showGroup(headings.places, others.places, createPlaceItem);
      return;
    }

    resultsArea.append(createElement("p", "more others-found", showsCloseMatches
      ? `There ${isSingle(others) ? "is" : "are"} ${foundElsewhere} with a close name in other parts of the family.`
      : `${found.length > 0 ? "Also found" : "Found"} ${foundElsewhere} in other parts of the family.`));
    resultsArea.append(createButton(`Show ${foundElsewhere}`, () => {
      includesOtherSides = true;
      rememberSearch();
      showResults();
      focusOnResult(others.people.length > 0 ? headings.people : headings.places, 0);
    }));
  }

  /** Screen readers hear the result once typing pauses, not after every letter. */
  function announceSoon(): void {
    clearTimeout(announcementTimer);
    announcementTimer = setTimeout(() => {
      const more = resultsArea.querySelector("p.others-found")?.textContent ?? "";
      announcement.textContent = `${status.textContent} ${more}`.trim();
    }, 700);
  }

  function startSearch(): void {
    includesOtherSides = false;
    showsAll = false;
    rememberSearch();
    showResults();
    announceSoon();
  }

  /** Keeps the search in the address, so that going back from a result shows the results again. */
  function rememberSearch(): void {
    try {
      history.replaceState({ includesOtherSides, showsAll }, "", `?q=${encodeURIComponent(searchBox.value.trim())}`);
    } catch {
      // Some browsers do not allow this for a page opened from a folder.
    }
  }

  searchBox.addEventListener("input", startSearch);
  form.addEventListener("submit", event => {
    event.preventDefault();
    startSearch();
  });

  // The side may have changed since the page was last shown.
  addEventListener("pageshow", event => {
    if (event.persisted) {
      showResults();
    }
  });

  searchBox.value = new URLSearchParams(location.search).get("q") ?? "";
  showResults();
  // With results already showing, the keyboard on a phone would cover them.
  if (searchBox.value === "") {
    searchBox.focus();
  }
})();
