// Marks the page with the reader's side of the family. The styles then show only what belongs to that side.
// This runs before the page is drawn, so that nothing appears and then vanishes.

(() => {
  const storageName = "side-of-the-family";
  const script = document.currentScript as HTMLScriptElement;
  const sideCount = Number(script.dataset.sideCount);
  const pageAsksForSide = script.dataset.asksForSide !== undefined;

  function isSide(value: string | null): value is string {
    return value === "everyone" || (/^[1-9]$/.test(value ?? "") && Number(value) <= sideCount);
  }

  // Some browsers refuse to store anything. The site still works then, but forgets the answer.
  function readStoredSide(): string | null {
    try {
      return localStorage.getItem(storageName);
    } catch {
      return null;
    }
  }

  function storeSide(side: string): void {
    try {
      localStorage.setItem(storageName, side);
    } catch {
      // Nothing to do.
    }
  }

  /** Otherwise going back to this address, or sharing it, would change the side again. */
  function removeSideFromAddress(address: URLSearchParams): void {
    address.delete("side");
    try {
      history.replaceState(history.state, "", `${location.pathname}${address.size > 0 ? `?${address}` : ""}${location.hash}`);
    } catch {
      // Some browsers do not allow this for a page opened from a folder.
    }
  }

  function markPage(): void {
    const address = new URLSearchParams(location.search);
    const requestedSide = address.get("side");
    if (isSide(requestedSide)) {
      storeSide(requestedSide);
    }

    const storedSide = readStoredSide();
    const side = isSide(requestedSide) ? requestedSide : isSide(storedSide) ? storedSide : "none";
    document.documentElement.dataset.side = side;
    document.documentElement.toggleAttribute("data-shows-others", address.has("others"));
    document.documentElement.toggleAttribute("data-choosing", pageAsksForSide && side === "none");

    // If nothing could be stored, the address is the only record of the answer.
    if (address.has("side") && storedSide === side) {
      removeSideFromAddress(address);
    }
  }

  markPage();

  /** The list of sides stays open by itself until its button is pressed again, so this closes it sooner. */
  function closeSideList(): void {
    document.querySelector(".chosen-side")?.removeAttribute("open");
  }

  function closeSideListIfOutside(event: Event): void {
    if (!(event.target instanceof Element && event.target.closest(".chosen-side"))) {
      closeSideList();
    }
  }

  // Going back can bring up a page as it was before the side was changed.
  addEventListener("pageshow", event => {
    if (event.persisted) {
      markPage();
      closeSideList();
    }
  });

  addEventListener("click", closeSideListIfOutside);
  addEventListener("focusin", closeSideListIfOutside);
  addEventListener("keydown", event => {
    const button = document.querySelector<HTMLElement>(".chosen-side[open] summary");
    if (event.key === "Escape" && button !== null) {
      closeSideList();
      button.focus();
    }
  });
})();
