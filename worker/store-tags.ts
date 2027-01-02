// Slice 643: the store tags, worked out from the books themselves (a book's files never set one). At most one tag per book, in the order
// New, Kids' favourite, Popular. The daily cron ranks the play counts in the STATS D1 and saves the result in `store_tags`; the list
// serves the latest saved day. With no counts only New can be earned.

import { PlayMetric, addDays, isoDay } from "./stats-rollup.ts";
import { stampBooks } from "./book-changes.ts";

/** Slice 643: the wire name of Kids' favourite; the app's StoreContractTests reads this line, so both sides use one spelling. */
export const KIDS_FAVOURITE = "KidsFavourite";

/** The closed set of store tags, in the order a book that qualifies for more than one takes them. */
export const STORE_TAGS = ["New", KIDS_FAVOURITE, "Popular"] as const;
export type StoreTag = (typeof STORE_TAGS)[number];

/** A book is New when it is among this many most recently added ones... */
export const NEWEST_COUNT = 3;
/** ...or was added within this many days. */
export const NEW_FOR_DAYS = 30;
/** A book needs this many finishing families to rank as Kids' favourite, and this many starting families to rank as Popular. */
export const MIN_FAMILIES = 5;
/** Kids' favourite and Popular each go to this many books. */
export const TOP_COUNT = 3;
/** Popular counts the families who started a book in this many days, the day of the run included. */
export const STARTED_WINDOW_DAYS = 30;

const DAY_MS = 86_400_000;

/** One book's families: who finished it (ever), who finished and then played it again, and who started it in the window. */
export interface PlayCounts {
  readonly finished: number;
  readonly replayed: number;
  readonly started: number;
}

const NO_PLAYS: PlayCounts = { finished: 0, replayed: 0, started: 0 };

export interface TagCandidate {
  readonly id: string;
  /** When the book was added: meta's `addedAt`, else its date-only `added`, else null. */
  readonly added: string | null;
}

/** When the book was added, in milliseconds; null when it names no date that can be read. */
function addedTime(book: TagCandidate): number | null {
  const time = book.added === null ? Number.NaN : Date.parse(book.added);
  return Number.isNaN(time) ? null : time;
}

/** Sort order of two books by date, the newer first; a book with no readable date is the oldest; equal dates go by id. */
function newerFirst(a: TagCandidate, b: TagCandidate): number {
  return (addedTime(b) ?? 0) - (addedTime(a) ?? 0) || a.id.localeCompare(b.id);
}

/** The ids that are New: the most recently added ones and every book added lately. A book with no readable date is never New. */
function newIds(books: readonly TagCandidate[], now: number): string[] {
  const dated = books.filter((book) => addedTime(book) !== null).sort(newerFirst);
  return dated.filter((book, rank) => rank < NEWEST_COUNT || now - (addedTime(book) ?? 0) <= NEW_FOR_DAYS * DAY_MS).map((book) => book.id);
}

/** The `TOP_COUNT` best books by `score` among those with `MIN_FAMILIES` of `families`; a tie goes to more finishing families, then the newer book. */
function topIds(books: readonly TagCandidate[], counts: ReadonlyMap<string, PlayCounts>, families: (plays: PlayCounts) => number, score: (plays: PlayCounts) => number): string[] {
  return books
    .map((book) => ({ book, plays: counts.get(book.id) ?? NO_PLAYS }))
    .filter(({ plays }) => families(plays) >= MIN_FAMILIES)
    .sort((a, b) => score(b.plays) - score(a.plays) || b.plays.finished - a.plays.finished || newerFirst(a.book, b.book))
    .slice(0, TOP_COUNT)
    .map(({ book }) => book.id);
}

/** The tag of every book that has one, by id; `now` is in milliseconds. */
export function storeTagsOf(books: readonly TagCandidate[], now: number, counts: ReadonlyMap<string, PlayCounts> = new Map()): Map<string, StoreTag> {
  const ranked: Record<StoreTag, readonly string[]> = {
    New: newIds(books, now),
    [KIDS_FAVOURITE]: topIds(books, counts, (plays) => plays.finished, (plays) => plays.replayed / plays.finished),
    Popular: topIds(books, counts, (plays) => plays.started, (plays) => plays.started),
  };
  // Every list is ranked over all books first; then a book takes the first tag of STORE_TAGS it is in, so no book moves up into a place another tag took.
  const tags = new Map<string, StoreTag>();
  for (const tag of STORE_TAGS) for (const id of ranked[tag]) if (!tags.has(id)) tags.set(id, tag);
  return tags;
}

const PLAY_COUNTS_SQL = `SELECT book,
  SUM(CASE WHEN metric = ?1 THEN value ELSE 0 END) AS finished,
  SUM(CASE WHEN metric = ?2 THEN value ELSE 0 END) AS replayed,
  SUM(CASE WHEN metric = ?3 AND day >= ?4 THEN value ELSE 0 END) AS started
FROM daily_stats WHERE metric IN (?1, ?2, ?3) GROUP BY book`;
const LATEST_TAGS_SQL = "SELECT book, tag FROM store_tags WHERE day = (SELECT MAX(day) FROM store_tags)";
const DELETE_DAY_SQL = "DELETE FROM store_tags WHERE day = ?1";
const INSERT_TAGS_SQL = "INSERT INTO store_tags (book, tag, day) SELECT json_extract(value, '$.book'), json_extract(value, '$.tag'), ?2 FROM json_each(?1)";
/** Slice 786 B2: `meta` row with the day of the tags in `book_tags`. Without it the list still reads the latest `store_tags` day (the first deploy, before the first daily run). */
export const META_BOOK_TAGS_DAY = "book_tags_day";
// Only Kids' favourite and Popular are saved (New is worked out when the list is built), and only for books that exist in `books` (foreign key).
const DELETE_BOOK_TAGS_SQL = "DELETE FROM book_tags";
const INSERT_BOOK_TAGS_SQL = `INSERT INTO book_tags (book_id, tag_code) SELECT j.book, j.tag FROM (SELECT json_extract(value, '$.book') AS book, json_extract(value, '$.tag') AS tag FROM json_each(?1)) j JOIN books b ON b.book_id = j.book WHERE j.tag <> 'New'`;
const MARK_BOOK_TAGS_SQL = "INSERT INTO meta (key, value) VALUES (?1, ?2) ON CONFLICT (key) DO UPDATE SET value = excluded.value";

/** Every book's play counts, all platforms added up; `today` is the day of the run (yyyy-mm-dd, UTC). */
export async function readPlayCounts(db: D1Database, today: string): Promise<Map<string, PlayCounts>> {
  const since = addDays(today, 1 - STARTED_WINDOW_DAYS);
  const { results } = await db.prepare(PLAY_COUNTS_SQL).bind(PlayMetric.FirstFinish, PlayMetric.Replayed, PlayMetric.StartedMonth, since).all<PlayCounts & { book: string }>();
  return new Map(results.map(({ book, finished, replayed, started }) => [book, { finished, replayed, started }]));
}

/**
 * Replaces the day's saved tags in one transaction, so a second run of a day leaves no old row, and replaces `book_tags` in the same transaction
 * (a day on which no book earns a tag empties it: the old ones never come back).
 */
export async function saveStoreTags(db: D1Database, tags: ReadonlyMap<string, StoreTag>, day: string, now: () => Date = () => new Date()): Promise<void> {
  const rows = JSON.stringify([...tags].map(([book, tag]) => ({ book, tag })));
  const before = await savedBookTags(db);
  await saveTagRows(db, rows, day);
  await stampBooks(db, booksWithNewTags(before, tags), now().toISOString()); // Slice 789 B2: a book whose saved tag changed is dated, for every reader
}

/** The (book, tag) pairs `book_tags` holds now, or null when they cannot be read (a run that cannot tell dates every book that has a tag now). Never throws. */
async function savedBookTags(db: D1Database): Promise<ReadonlySet<string> | null> {
  try {
    const { results } = await db.prepare("SELECT book_id, tag_code FROM book_tags").all<{ book_id: string; tag_code: string }>();
    return new Set(results.map((row) => `${row.book_id}|${row.tag_code}`));
  } catch {
    return null; // no-fallback: unknown old tags only means every book with a tag is dated; never a failed save
  }
}

/** The books whose saved tag differs from `before` (a tag gone, added or changed); all books of the new set when the old one is unknown. Only Kids' favourite and Popular are saved. */
export function booksWithNewTags(before: ReadonlySet<string> | null, tags: ReadonlyMap<string, StoreTag>): string[] {
  const saved = [...tags].filter(([, tag]) => tag !== "New");
  const now = new Set(saved.map(([book, tag]) => `${book}|${tag}`));
  if (before === null) return saved.map(([book]) => book);
  const gone = [...before].filter((pair) => !now.has(pair)).map((pair) => pair.split("|")[0] as string);
  const added = saved.filter(([book, tag]) => !before.has(`${book}|${tag}`)).map(([book]) => book);
  return [...new Set([...gone, ...added])];
}

async function saveTagRows(db: D1Database, rows: string, day: string): Promise<void> {
  await db.batch([
    db.prepare(DELETE_DAY_SQL).bind(day),
    db.prepare(INSERT_TAGS_SQL).bind(rows, day),
    db.prepare(DELETE_BOOK_TAGS_SQL),
    db.prepare(INSERT_BOOK_TAGS_SQL).bind(rows),
    db.prepare(MARK_BOOK_TAGS_SQL).bind(META_BOOK_TAGS_DAY, day),
  ]);
}

/** The latest saved day's tags by book id (a tag this Worker does not know is left out); null when no day was ever saved. */
export async function readStoreTags(db: D1Database): Promise<Map<string, StoreTag> | null> {
  const { results } = await db.prepare(LATEST_TAGS_SQL).bind().all<{ book: string; tag: string }>();
  if (results.length === 0) return null;
  const known = results.filter((row): row is { book: string; tag: StoreTag } => (STORE_TAGS as readonly string[]).includes(row.tag));
  return new Map(known.map(({ book, tag }) => [book, tag]));
}

/** One run's tags: the counts from D1, ranked over `books` and saved under the run's day. */
export async function computeStoreTags(db: D1Database, books: readonly TagCandidate[], now: number): Promise<number> {
  const today = isoDay(now);
  const tags = storeTagsOf(books, now, await readPlayCounts(db, today));
  await saveStoreTags(db, tags, today);
  console.log(`store tags: saved ${tags.size} of ${books.length} books for ${today}`);
  return tags.size;
}
