// Puts today's person on each side's home page.

(() => {
  const today = new Date();
  const candidates = [...document.querySelectorAll<HTMLTemplateElement>("template[data-meet-sides]")].map(template => ({
    template,
    sides: template.dataset.meetSides!.split(" "),
    turns: template.dataset.meetTurns!.split(" "),
    days: [...template.content.querySelectorAll<HTMLElement>("[data-day]")].map(line => line.dataset.day!),
  }));

  for (const place of document.querySelectorAll<HTMLElement>("[data-meet]")) {
    const chosen = chooseForDay(candidates, place.dataset.meet!, today);
    if (chosen === undefined) {
      continue;
    }

    const person = document.importNode(chosen.template.content, true);
    for (const line of person.querySelectorAll<HTMLElement>("[data-day]")) {
      if (line.dataset.day !== describeDay(today)) {
        line.remove();
      }
    }

    place.replaceChildren(person);
    place.hidden = false;
  }
})();
