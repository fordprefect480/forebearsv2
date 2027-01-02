// Lays out a name on a card in the tree: first names, and then the surname in capitals. The tests use it too.

interface CardName {
  /** Empty if only a surname is known. */
  readonly given: string;
  /** In capitals, with anything that follows it, such as "PhD". Empty if no surname is recorded. */
  readonly surname: string;
}

function splitCardName(name: string, surname: string | undefined): CardName {
  const start = surname === undefined ? -1 : ` ${name} `.lastIndexOf(` ${surname} `);
  return start < 0
    ? { given: name, surname: "" }
    : { given: name.slice(0, start).trim(), surname: capitaliseSurname(surname!) + name.slice(start + surname!.length) };
}

/** Keeps the small letters of names such as "McKay", which becomes "McKAY". */
function capitaliseSurname(surname: string): string {
  return surname.replace(/[^\s-]+/g, word => {
    const start = /^\p{Lu}\p{Ll}+(?=\p{Lu})/u.exec(word)?.[0] ?? "";
    return start + word.slice(start.length).toUpperCase();
  });
}

/** Shortens every name after the first, as in "William C. J.". */
function shortenMiddleNames(given: string): string {
  return given.split(" ").map((name, position) => position > 0 && /^\p{Lu}[^.]/u.test(name) ? `${name.charAt(0)}.` : name).join(" ");
}
