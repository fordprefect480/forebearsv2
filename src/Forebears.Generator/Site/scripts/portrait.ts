// When the reader opens someone's page by their small photo or the name beside it, the photo grows into the portrait on
// that page. Going back, it shrinks again. The styles allow this only for readers who have not asked for less motion.
// Browsers that cannot do it open the page as usual. This runs before the page is drawn.

(() => {
  const lastPageKey = "last-page";

  interface PageChange {
    readonly navigationType: string;
    readonly entry: NavigationHistoryEntry | null;
    readonly from: NavigationHistoryEntry | null;
  }

  function isGoingBack({ navigationType, entry, from }: PageChange): boolean {
    return navigationType === "traverse" && entry !== null && from !== null && entry.index < from.index;
  }

  // The site keeps its addresses private, so the browser does not say which page the reader came from.
  function rememberPage(): void {
    try {
      sessionStorage.setItem(lastPageKey, location.href);
    } catch {
      // Without storage, going back simply has no movement.
    }
  }

  function recallLastPage(): string | null {
    try {
      return sessionStorage.getItem(lastPageKey);
    } catch {
      return null;
    }
  }

  function findPortrait(): HTMLImageElement | null {
    return document.querySelector<HTMLImageElement>(".page-start .opening-photo img");
  }

  /** The link that a photo belongs to. On the card of someone to meet, it is on the name and covers the photo. */
  function findLink(photo: HTMLElement): HTMLAnchorElement {
    return photo.closest("a") ?? photo.closest(".meet")!.querySelector("a")!;
  }

  /** Finds a small photo on screen that leads to the page. If there are several, the one the reader chose comes first. */
  function findSmallPhoto(url: string | null): HTMLImageElement | null {
    const page = url?.split(/[?#]/)[0];
    const photos = [...document.querySelectorAll<HTMLImageElement>("a img, .meet .opening-photo img")];
    const shown = photos.filter(photo => {
      const { top, bottom } = photo.getBoundingClientRect();
      return findLink(photo).href === page && bottom > 0 && top < innerHeight;
    });
    return shown.find(photo => findLink(photo) === document.activeElement) ?? shown[0] ?? null;
  }

  /** The site's name and menu, if they are at the top of the screen. Naming them keeps them still. */
  function findHeader(): HTMLElement | null {
    const header = document.querySelector<HTMLElement>(".site-header");
    return header !== null && header.getBoundingClientRect().top > -1 ? header : null;
  }

  /** Moves the photo from one page to the other. Without one at both ends, the page changes at once. */
  function move(transition: ViewTransition, photo: HTMLImageElement | null, isShrinking: boolean): void {
    if (photo === null) {
      transition.skipTransition();
      return;
    }

    const names = new Map<HTMLElement, string>([[photo, isShrinking ? "shrinking-portrait" : "growing-portrait"]]);
    const header = findHeader();
    if (header !== null) {
      names.set(header, "site-header");
    }

    names.forEach((name, element) => element.style.setProperty("view-transition-name", name));
    // The styles draw this photo in the moving frame.
    const root = document.documentElement;
    root.style.setProperty("--moving-photo", `url("${photo.src}")`);
    // The browser may keep this page to go back to, so the names must not stay behind.
    const clear = () => {
      names.forEach((_, element) => element.style.removeProperty("view-transition-name"));
      root.style.removeProperty("--moving-photo");
    };
    transition.finished.then(clear, clear);
  }

  addEventListener("pageswap", ({ viewTransition, activation }) => {
    rememberPage();
    if (viewTransition && activation) {
      const isBack = isGoingBack(activation);
      move(viewTransition, isBack ? findPortrait() : findSmallPhoto(activation.entry?.url ?? null), isBack);
    }
  });

  addEventListener("pagereveal", ({ viewTransition }) => {
    // Some versions of Safari have page transitions without this. They change the page at once.
    const activation = "navigation" in window ? navigation.activation : null;
    if (viewTransition && activation) {
      const isBack = isGoingBack(activation);
      move(viewTransition, isBack ? findSmallPhoto(recallLastPage()) : findPortrait(), isBack);
    }
  });
})();
