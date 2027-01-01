// Runs on a person's page. If the reader has said in the tree who they are, it says how this person is related to them.
// Only those readers download the family's data.

(() => {
  const script = document.currentScript as HTMLScriptElement;
  const place = document.getElementById("relationship");
  const me = readMe();
  if (place === null || me === null) {
    return;
  }

  const person = place.dataset.person!;
  const dataScript = document.createElement("script");
  dataScript.src = script.dataset.tree!;
  dataScript.addEventListener("load", () => {
    const words = person === me ? "This is you." : describeRelationship(treeData, me, person);
    place.textContent = words;
    place.hidden = words === null;
  });
  document.head.append(dataScript);
})();
