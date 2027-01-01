// Runs on a person's page. If the reader has said who they are, it says how this person is related to them. If not, the
// page of someone living offers "This is me". Only readers who have said so download the family's data.

(() => {
  const script = document.currentScript as HTMLScriptElement;
  const place = document.getElementById("relationship");
  if (place === null) {
    return;
  }

  const offer = document.getElementById("this-is-me");
  const person = place.dataset.person!;
  let hasData = false;

  function describe(): void {
    const me = readMe();
    const words = me === null ? null : person === me ? "This is you." : describeRelationship(treeData, me, person);
    place!.textContent = words;
    place!.hidden = words === null;
  }

  function update(): void {
    const me = readMe();
    if (offer !== null) {
      offer.hidden = me !== null;
    }

    if (me === null || hasData) {
      describe();
      return;
    }

    const dataScript = document.createElement("script");
    dataScript.src = script.dataset.tree!;
    dataScript.addEventListener("load", () => {
      hasData = true;
      refreshMe(treeData.people);
      describe();
    });
    document.head.append(dataScript);
  }

  offer?.querySelector("button")!.addEventListener("click", () => {
    const { name, line, sides } = offer.dataset;
    if (chooseMe({ id: person, name: name!, line: line === undefined ? undefined : Number(line), branches: sides!.split(" ").filter(side => side !== "").map(Number) })) {
      place.tabIndex = -1;
      // The button has gone, and this takes its place once the data has loaded.
      place.hidden = false;
      place.textContent = "This is you.";
      place.focus();
    } else {
      offer.textContent = "This browser would not remember that.";
    }
  });
  addEventListener(meChangeEvent, update);
  addEventListener("pageshow", event => {
    if (event.persisted) {
      update();
    }
  });
  update();
})();
