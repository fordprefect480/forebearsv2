// Finds people and places by name. This file does not touch the page, so it can be tested on its own.

interface SearchPerson {
  name: string;
  otherNames?: string[];
  dates?: string;
  line?: number;
  branches: number[];
  page: string;
}

interface SearchPlace {
  name: string;
  within?: string;
  branches: number[];
  page: string;
}

interface SearchData {
  lineNames: string[];
  people: SearchPerson[];
  places: SearchPlace[];
}

interface SearchResults {
  people: SearchPerson[];
  places: SearchPlace[];
}

// These letters have no accent to remove, so they need their own replacements.
const plainLetters: Record<string, string> = { "ł": "l", "ø": "o", "đ": "d", "ð": "d", "þ": "th", "ß": "ss", "æ": "ae", "œ": "oe", "ı": "i" };

/** Splits text into words, ignoring capitals, accents and punctuation. "O'Brien" stays one word. */
function splitIntoWords(text: string): string[] {
  return text
    .toLowerCase()
    .normalize("NFD")
    .replace(/\p{Mark}/gu, "")
    .replace(/['’‘`]/g, "")
    .replace(/[łøđðþßæœı]/g, letter => plainLetters[letter])
    .split(/[^\p{Letter}\p{Number}]+/u)
    .filter(word => word.length > 0);
}

/** A single letter would find almost everyone. */
function isTooShort(typedWords: string[]): boolean {
  return typedWords.join("").length < 2;
}

/**
 * Every word typed must be found. Returns 0 for the best match, higher for weaker ones, or null for none.
 */
function rankMatch(typedWords: string[], mainWords: string[], otherWords: string[]): number | null {
  const allWords = mainWords.concat(otherWords);
  const isFoundIn = (words: string[], test: (word: string, typed: string) => boolean): boolean =>
    typedWords.every(typed => words.some(word => test(word, typed)));

  if (isFoundIn(mainWords, (word, typed) => word === typed)) return 0;
  if (isFoundIn(mainWords, (word, typed) => word.startsWith(typed))) return 1;
  if (isFoundIn(allWords, (word, typed) => word.startsWith(typed))) return 2;
  if (isFoundIn(allWords, (word, typed) => word.includes(typed))) return 3;
  return null;
}

function findMatches(data: SearchData, typedText: string): SearchResults {
  const typedWords = splitIntoWords(typedText);
  if (isTooShort(typedWords)) {
    return { people: [], places: [] };
  }

  return {
    people: keepMatches(data.people, person => rankMatch(typedWords, splitIntoWords(person.name), splitIntoWords((person.otherNames ?? []).join(" ")))),
    // Without this, the name of a country would find every place in it.
    places: keepMatches(data.places, place => {
      const nameWords = splitIntoWords(place.name);
      const isNamed = typedWords.some(typed => nameWords.some(word => word.includes(typed)));
      return isNamed ? rankMatch(typedWords, nameWords, splitIntoWords(place.within ?? "")) : null;
    }),
  };
}

/** Finds names that differ from the typed words by a letter or two. For use when nothing else is found. */
function findCloseMatches(data: SearchData, typedText: string): SearchResults {
  const typedWords = splitIntoWords(typedText);
  if (isTooShort(typedWords)) {
    return { people: [], places: [] };
  }

  return {
    people: keepMatches(data.people, person => countAllSlips(typedWords, splitIntoWords([person.name, ...person.otherNames ?? []].join(" ")))),
    places: keepMatches(data.places, place => countAllSlips(typedWords, splitIntoWords(place.name))),
  };
}

/** Every typed word must be found or be close. Returns null if any is not. */
function countAllSlips(typedWords: string[], words: string[]): number | null {
  let total = 0;
  for (const typed of typedWords) {
    const fewest = Math.min(...words.map(word => word.startsWith(typed) ? 0 : countSlips(word, typed)));
    if (fewest > findMostSlips(typed)) {
      return null;
    }
    total += fewest;
  }
  return total;
}

/** Short words must be right, because too many others are only a letter away. */
function findMostSlips(typed: string): number {
  return typed.length < 4 ? 0 : typed.length < 8 ? 1 : 2;
}

function isClose(word: string, typed: string): boolean {
  return countSlips(word, typed) <= findMostSlips(typed);
}

/** Counts the letters that are wrong, missing, extra or swapped with the next one. */
function countSlips(word: string, typed: string): number {
  if (Math.abs(word.length - typed.length) > 2) {
    return Infinity;
  }

  // Each row compares the first letters of "word" with every possible start of "typed".
  let rowBefore: number[] = [];
  let previousRow = Array.from({ length: typed.length + 1 }, (_, column) => column);
  for (let i = 1; i <= word.length; i++) {
    const row = [i];
    for (let j = 1; j <= typed.length; j++) {
      const isSame = word[i - 1] === typed[j - 1];
      row[j] = Math.min(previousRow[j] + 1, row[j - 1] + 1, previousRow[j - 1] + (isSame ? 0 : 1));
      if (i > 1 && j > 1 && word[i - 1] === typed[j - 2] && word[i - 2] === typed[j - 1]) {
        row[j] = Math.min(row[j], rowBefore[j - 2] + 1);
      }
    }
    rowBefore = previousRow;
    previousRow = row;
  }
  return previousRow[typed.length];
}

/** The data is already in alphabetical order, and equal matches stay in it. */
function keepMatches<Item>(items: Item[], rank: (item: Item) => number | null): Item[] {
  return items
    .map(item => ({ item, rank: rank(item) }))
    .filter((match): match is { item: Item; rank: number } => match.rank !== null)
    .sort((first, second) => first.rank - second.rank)
    .map(match => match.item);
}

/** Puts the side that is showing first. Each part stays in the order it was in. */
function putSideFirst<Item extends { branches: number[] }>(items: Item[], side: number | null): Item[] {
  const isOnSide = (item: Item): boolean => side === null || item.branches.includes(side);
  return [...items.filter(isOnSide), ...items.filter(item => !isOnSide(item))];
}

/** Returns the name that explains why someone was found, if their main name does not. */
function findMatchingOtherName(person: SearchPerson, typedText: string, allowsSlips = false): string | null {
  const isMatch = (word: string, typed: string): boolean => word.includes(typed) || (allowsSlips && isClose(word, typed));
  const typedWords = splitIntoWords(typedText);
  const mainWords = splitIntoWords(person.name);
  const unexplainedWords = typedWords.filter(typed => !mainWords.some(word => isMatch(word, typed)));
  return person.otherNames?.find(name => splitIntoWords(name).some(word => unexplainedWords.some(typed => isMatch(word, typed)))) ?? null;
}
