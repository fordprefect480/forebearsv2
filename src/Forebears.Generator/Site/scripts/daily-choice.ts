// Chooses whom a home page introduces today.

interface DailyCandidate {
  sides: string[];
  /** The sides on which they take turns. On others, they appear only on their anniversaries. */
  turns: string[];
  /** Birthdays and wedding days, such as "3-2" for 2 March. */
  days: string[];
}

/** The day of the year in the reader's own time zone, such as "3-2" for 2 March. */
function describeDay(date: Date): string {
  return `${date.getMonth() + 1}-${date.getDate()}`;
}

/**
 * Someone with an anniversary today comes first. If there are several, a different one is chosen each year.
 * On other days, everyone takes turns. The answer stays the same all day.
 */
function chooseForDay<T extends DailyCandidate>(candidates: T[], side: string, date: Date): T | undefined {
  const today = describeDay(date);
  const onSide = candidates.filter(candidate => candidate.sides.includes(side));
  const celebrating = onSide.filter(candidate => candidate.days.includes(today));
  if (celebrating.length > 0) {
    return celebrating[date.getFullYear() % celebrating.length];
  }

  const waiting = onSide.filter(candidate => candidate.turns.includes(side));
  const dayNumber = Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()) / 86_400_000;
  return waiting[dayNumber % waiting.length];
}
