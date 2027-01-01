// Fills in who the reader is in the menu at the top of every page. It runs right after the menu, so that nothing moves later.

(() => {
  const menu = document.querySelector<HTMLDetailsElement>(".chosen-side")!;

  function showMe(): void {
    const card = readMeCard();
    menu.classList.toggle("has-me", card !== null);
    menu.querySelector(".me-tab")!.className = `me-tab ${findLineClass(card?.line)}`;
    menu.querySelectorAll<HTMLElement>(".me-name").forEach(name => {
      name.textContent = card?.name ?? "";
      // A long name may be cut off.
      name.title = name.textContent;
    });
  }

  menu.querySelector(".me-tab button")!.addEventListener("click", () => {
    chooseMe(null);
    // The button has gone.
    menu.querySelector("summary")!.focus();
  });
  addEventListener(meChangeEvent, showMe);
  addEventListener("pageshow", event => {
    if (event.persisted) {
      showMe();
    }
  });
  showMe();
})();
