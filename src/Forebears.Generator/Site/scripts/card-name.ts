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

/** Joins birth and death as YearText.cs does, as in "1901–1970" or "c. 1907 – 1975". The dash has spaces if either side has words. */
function joinLifespan(born: string, died: string): string {
  return /^\d+$/.test(born + died) ? `${born}–${died}` : `${born} – ${died}`;
}

/** Says nearly the same in fewer letters, as in "c. 1850 – 1900" or "1892–1896 to 1960". */
function shortenDates(dates: string): string {
  // A range, or "before" a year, already shows that it is an estimate.
  const shorten = (date: string): string => date
    .replace(/^(\d{4}) \(est\.\)$/, "c. $1")
    .replace(/ \(est\.\)$/, "")
    .replace(/(\d{4}) to (\d{4})/, "$1–$2")
    .replace(/^about /, "c. ");
  const [, born, died] = /^Born (.+), died (.+)$/.exec(dates) ?? [];
  const [, event, date] = /^(Born and died|Born|Died) (.+)$/.exec(dates) ?? [];
  // Beside a range of years, a second dash would be unclear.
  return born !== undefined ? / to /.test(born + died) ? `${shorten(born)} to ${shorten(died)}` : joinLifespan(shorten(born), shorten(died))
    : event !== undefined ? `${event} ${shorten(date)}`
    : dates.replace(/\babout /gi, "c. ");
}
