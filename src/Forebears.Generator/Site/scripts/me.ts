// Who the reader is, and which side of the family the site shows. Both are kept only in this browser.

const meStorageName = "this-is-me";
/** What the menu on every page shows, so that only the tree and people's pages need the family's data. */
const meCardStorageName = "this-is-me-card";
const sideStorageName = "side-of-the-family";
/** Sent to the window when the reader says who they are, or takes it back. */
const meChangeEvent = "mechange";

interface MeCard {
  readonly name: string;
  readonly line?: number;
}

interface Me extends MeCard {
  readonly id: string;
  /** The numbers of the sides they belong to. */
  readonly branches: readonly number[];
}

/** Some browsers refuse to store anything. The site still works then, but forgets the answer. */
function readStored(name: string): string | null {
  try {
    return localStorage.getItem(name);
  } catch {
    return null;
  }
}

/** Returns false if the browser refuses. */
function store(name: string, value: string | null): boolean {
  try {
    if (value === null) {
      localStorage.removeItem(name);
    } else {
      localStorage.setItem(name, value);
    }

    return true;
  } catch {
    return false;
  }
}

/** The reader's ID, if they have said who they are. */
function readMe(): string | null {
  return readStored(meStorageName);
}

/** Null if the reader has not said who they are, or said so before their name was kept too. */
function readMeCard(): MeCard | null {
  const stored = readMe() === null ? null : readStored(meCardStorageName);
  try {
    return stored === null ? null : JSON.parse(stored) as MeCard;
  } catch {
    return null;
  }
}

function createMeCard({ name, line }: MeCard): string {
  return JSON.stringify({ name, line });
}

/** The number of the side that the site shows, which side.ts puts on the page. Null for everyone. */
function findChosenSide(): number | null {
  return Number(document.documentElement.dataset.side) || null;
}

/** The class that gives something the colour of a side. Must match PageLayout.LineClass. */
function findLineClass(line: number | undefined): string {
  return `line-${line ?? "none"}`;
}

/** Someone from several sides sees everyone, because one side would hide some of their own family. */
function findSideOf(branches: readonly number[]): string {
  return branches.length === 1 ? String(branches[0]) : "everyone";
}

/** Also shows the reader's own side. Taking it back leaves the side as it is. Returns false if the browser will not remember. */
function chooseMe(me: Me | null): boolean {
  if (!store(meStorageName, me?.id ?? null)) {
    return false;
  }

  store(meCardStorageName, me === null ? null : createMeCard(me));
  if (me !== null) {
    store(sideStorageName, findSideOf(me.branches));
  }

  dispatchEvent(new Event(meChangeEvent));
  return true;
}

/** Keeps the stored name right after the site is rebuilt, and forgets a reader who is no longer on it. */
function refreshMe(people: readonly Me[]): void {
  const id = readMe();
  if (id === null) {
    return;
  }

  const me = people.find(person => person.id === id);
  if (me === undefined) {
    chooseMe(null);
  } else if (readStored(meCardStorageName) !== createMeCard(me) && store(meCardStorageName, createMeCard(me))) {
    dispatchEvent(new Event(meChangeEvent));
  }
}
