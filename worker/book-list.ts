// Slice 786 part B: the list read from the tables (worker/schema/books.sql, filled by book-sync.ts) as the same StoryEntry values the bucket
// read gives, and the kept copy of the finished list (one file in the bucket) that answers when the database cannot. Only types come from
// stories.ts, so stories.ts can import this file. The tables hold the offered version only, so `held*` here say just that: routes that
// need more (covers, downloads, sound, paid checks) read the book's own folder fresh (decision 9).

import { META_BOOK_TAGS_DAY, STORE_TAGS } from "./store-tags.ts";
import type { StoreTag } from "./store-tags.ts";
import { paperbacksOf } from "./paperbacks.ts";
import type { PaperbackRow } from "./paperbacks.ts";
import { AUTHOR_NAMES_SQL, authorNamesOf, OTHER_WRITER_NAMES_SQL } from "./author-names.ts";
import type { AuthorNameRow, AuthorNames } from "./author-names.ts";
import { parseEdition } from "./book-editions.ts";
import type { Edition } from "./book-editions.ts";
import type { AudioPackInfo, StoreTheme, StoryEntry, StoryMeta } from "./stories.ts";

/** Raised when a StoryEntry field changes (a stored copy of an older shape is then never read). 6: the list comes from the tables (Slice 786 B); 7: adds `paperbacks` (Slice 775 E); 8: adds `authorNames` and the stored `writers` (Slice 776 A); 9: adds `editions` (Slice 806 A). */
export const SHARED_SCHEMA_VERSION = 9;
/** Slice 806 A: the kept file the Worker before editions writes. Its entries lack only the optional `editions`, so it still answers when the tables can't be read, until the first book update rewrites it. */
const KEPT_BEFORE_EDITIONS_VERSION = 8;

// The names of the writers with no listed book belong to the list they were read with, and every cache hands that list's array on, so they travel with it.
const otherWriters = new WeakMap<readonly StoryEntry[], AuthorNames>();

/** Puts `names` with the list `entries`, which is answered back; undefined leaves the list with none. */
export function carryWriterNames<T extends readonly StoryEntry[]>(entries: T, names: AuthorNames | undefined): T {
  if (names !== undefined) otherWriters.set(entries, names);
  return entries;
}

/** The names of the writers with no listed book of this list, or undefined for a list not read from the tables. */
export function writerNamesOf(entries: readonly StoryEntry[]): AuthorNames | undefined {
  return otherWriters.get(entries);
}
/** The kept copy of the finished list. Outside `dinoreader/stories/`, so no folder listing, `--verify` or delisting reads it as a book; no route builds this key. */
export const LIST_FILE_KEY = "dinoreader/book-list/list-v1.json";

const MAX_INSIDE_PICTURES = 3;
const JSON_TYPE = "application/json";
const LISTED = "book_id IN (SELECT book_id FROM books WHERE is_listed = 1)";

// The list's reads, in one D1 batch (one session). Column names are the short ones the assembly below reads.
const QUERIES = [
  "SELECT b.book_id AS id, b.original_language AS lang, a.age_min AS ageMin, a.age_max AS ageMax, b.access, b.author_line AS authorLine, b.version, b.format_version AS format, b.page_count AS pages, b.minutes, b.standard_bytes AS std, b.hd_bytes AS hd, b.quick_bytes AS quick, b.has_preview AS preview, b.added_at AS addedAt, b.added_on AS addedOn, b.has_cover AS cover, b.inside_pictures AS inside FROM books b LEFT JOIN age_ranges a ON a.age_range_id = b.age_range_id WHERE b.is_listed = 1",
  `SELECT book_id AS b, language_code AS l, title AS t, blurb AS d, credit_line AS c FROM book_texts WHERE ${LISTED}`,
  `SELECT ba.book_id AS b, a.name AS n FROM book_authors ba JOIN authors a ON a.author_id = ba.author_id WHERE ba.${LISTED} ORDER BY ba.book_id, ba.position`,
  `SELECT book_id AS b, theme_code AS t FROM book_themes WHERE ${LISTED} ORDER BY book_id, position`,
  `SELECT book_id AS b, language_code AS l, version AS v, bytes, reader_version AS reader, listen_seconds AS secs, listen_take AS take, has_preview AS preview FROM book_sound_versions WHERE ${LISTED}`,
  `SELECT book_id AS b, language_code AS l, reader_version AS r FROM book_sound_older_readers WHERE ${LISTED} ORDER BY book_id, language_code, reader_version`,
  `SELECT pb.book_id AS b, p.product_id AS id, p.price_group AS grp FROM product_books pb JOIN products p ON p.product_id = pb.product_id WHERE p.kind = 'book' AND pb.${LISTED}`,
  "SELECT book_id AS b, tag_code AS t FROM book_tags",
  `SELECT value FROM meta WHERE key = '${META_BOOK_TAGS_DAY}'`,
  "SELECT book AS b, tag AS t FROM store_tags WHERE day = (SELECT MAX(day) FROM store_tags)",
  `SELECT book_id AS b, language_code AS l, url AS u FROM paperbacks WHERE ${LISTED} ORDER BY book_id, language_code`,
  AUTHOR_NAMES_SQL,
  OTHER_WRITER_NAMES_SQL,
] as const;

type Row = Record<string, string | number | null>;

/** Where a read may be answered: a customer's list by any read copy; the kept file only by the primary, so it never holds a copy that lags the update that just wrote (Slice 786 B review). */
export const ReadFrom = { AnyCopy: "first-unconstrained", Primary: "first-primary" } as const;
export type ReadConstraint = (typeof ReadFrom)[keyof typeof ReadFrom];

/** What the list needs from the database: the entries (unsorted, no tags) and the saved tags (null: none saved). */
export interface TableList {
  readonly entries: StoryEntry[];
  readonly saved: ReadonlyMap<string, StoreTag> | null;
  /** The names of the writers no listed book has; `{}` when there are none. */
  readonly writers: AuthorNames;
}

function groupBy(rows: readonly Row[], key: string): Map<string, Row[]> {
  const grouped = new Map<string, Row[]>();
  for (const row of rows) {
    const id = row[key] as string;
    grouped.set(id, [...(grouped.get(id) ?? []), row]);
  }
  return grouped;
}

function textMaps(book: Row, texts: readonly Row[]): Pick<StoryMeta, "title" | "credits" | "titles" | "creditsByLanguage" | "blurbs"> {
  const own = texts.find((row) => row["l"] === book["lang"]);
  const others = texts.filter((row) => row["l"] !== book["lang"]);
  const pick = (rows: readonly Row[], field: string): Record<string, string> | null => {
    const kept = rows.filter((row) => row[field] !== null).map((row) => [row["l"] as string, row[field] as string] as const);
    return kept.length > 0 ? Object.fromEntries(kept) : null;
  };
  return { title: (own?.["t"] as string | null | undefined) ?? "", credits: (own?.["c"] as string | null | undefined) ?? null, titles: pick(others, "t"), creditsByLanguage: pick(others, "c"), blurbs: pick(texts, "d") };
}

function packOf(row: Row, older: readonly Row[]): AudioPackInfo {
  const listen = row["secs"] === null ? {} : { listenSeconds: row["secs"] as number, ...(row["take"] === null ? {} : { listenTake: row["take"] as number }) };
  const schema = row["reader"] === null ? {} : { "Schema-version": row["reader"] as number, "Compatibility-Schema-Versions": older.map((reader) => reader["r"] as number) };
  return { version: row["v"] as number, bytes: row["bytes"] as number | null, ...listen, ...schema };
}

function soundsOf(sounds: readonly Row[], older: readonly Row[]): Record<string, AudioPackInfo> | null {
  if (sounds.length === 0) return null;
  return Object.fromEntries(sounds.map((row) => [row["l"] as string, packOf(row, older.filter((reader) => reader["l"] === row["l"]))]));
}

function heldOf(sounds: readonly Row[], held: (row: Row) => boolean): Record<string, readonly number[]> {
  return Object.fromEntries(sounds.filter(held).map((row) => [row["l"] as string, [row["v"] as number]]));
}

/** Every table row a book's entry is made from. */
interface BookParts {
  readonly book: Row;
  readonly texts: readonly Row[];
  readonly authors: readonly Row[];
  readonly themes: readonly Row[];
  readonly sounds: readonly Row[];
  readonly older: readonly Row[];
  readonly product: Row | undefined;
  readonly paperbacks: readonly Row[];
  readonly authorNames: readonly Row[];
}

function metaOf(parts: BookParts, audio: Record<string, AudioPackInfo> | null): StoryMeta {
  const { book } = parts;
  const names = parts.authors.map((row) => row["n"] as string);
  return {
    schemaVersion: book["format"] as number, language: book["lang"] as string, version: book["version"] as number, pageCount: book["pages"] as number | null, minutes: book["minutes"] as number | null,
    added: book["addedOn"] as string | null, addedAt: book["addedAt"] as string | null, ageMin: book["ageMin"] as number | null, ageMax: book["ageMax"] as number | null,
    author: book["authorLine"] as string | null, authors: names.length > 0 ? names : null, ...textMaps(book, parts.texts),
    themes: parts.themes.map((row) => row["t"] as StoreTheme), audio, bytes: book["std"] as number | null, hdBytes: book["hd"] as number | null, quickBytes: book["quick"] as number | null,
    access: book["access"] as "free" | "paid", productId: (parts.product?.["id"] as string | undefined) ?? null, priceGroup: (parts.product?.["grp"] as string | null | undefined) ?? null,
  };
}

function entryOf(parts: BookParts): StoryEntry {
  const { book } = parts;
  const paperbacks = paperbacksOf(parts.paperbacks.map((row): PaperbackRow => ({ b: row["b"] as string, l: row["l"] as string, u: row["u"] as string })));
  const authorNames = authorNamesOf(parts.authorNames.map((row): AuthorNameRow => ({ n: row["n"] as string, l: row["l"] as string, t: row["t"] as string })));
  const version = book["version"] as number;
  const audio = soundsOf(parts.sounds, parts.older);
  const inside = Math.min(book["inside"] as number, MAX_INSIDE_PICTURES);
  return {
    id: book["id"] as string, meta: metaOf(parts, audio), version, hasCover: book["cover"] === 1, audio,
    heldAudio: heldOf(parts.sounds, () => true), heldHd: book["hd"] === null ? [] : [version], heldQuick: book["quick"] === null ? [] : [version],
    heldInside: Array.from({ length: inside }, (_unused, index) => index + 1), heldPreview: book["preview"] === 1 ? [version] : [], heldPreviewAudio: heldOf(parts.sounds, (row) => row["preview"] === 1),
    ...(paperbacks === null ? {} : { paperbacks }),
    ...(authorNames === null ? {} : { authorNames }),
  };
}

/** The saved tags: the `book_tags` rows once the daily job has written them (an empty set is then real: no book earned one), else the latest `store_tags` day. */
function savedTagsOf(markerRows: readonly Row[], bookTags: readonly Row[], storeTags: readonly Row[]): ReadonlyMap<string, StoreTag> | null {
  const rows = markerRows.length > 0 ? bookTags : storeTags;
  if (markerRows.length === 0 && rows.length === 0) return null;
  const known = rows.filter((row) => (STORE_TAGS as readonly string[]).includes(row["t"] as string));
  return new Map(known.map((row) => [row["b"] as string, row["t"] as StoreTag]));
}

/** The entries and saved tags from the answers of `QUERIES`, in their order. */
export function tableListOf(answers: readonly (readonly Row[])[]): TableList {
  const [books = [], texts = [], authors = [], themes = [], sounds = [], older = [], products = [], bookTags = [], marker = [], storeTags = [], paperbacks = [], authorNames = [], otherNames = []] = answers;
  const by = { texts: groupBy(texts, "b"), authors: groupBy(authors, "b"), themes: groupBy(themes, "b"), sounds: groupBy(sounds, "b"), older: groupBy(older, "b"), paperbacks: groupBy(paperbacks, "b"), authorNames: groupBy(authorNames, "b") };
  const entries = books.map((book) => {
    const id = book["id"] as string;
    const one = (map: Map<string, Row[]>): readonly Row[] => map.get(id) ?? [];
    return entryOf({ book, texts: one(by.texts), authors: one(by.authors), themes: one(by.themes), sounds: one(by.sounds), older: one(by.older), product: products.find((row) => row["b"] === id), paperbacks: one(by.paperbacks), authorNames: one(by.authorNames) });
  });
  const writers = authorNamesOf(otherNames.map((row): AuthorNameRow => ({ n: row["n"] as string, l: row["l"] as string, t: row["t"] as string }))) ?? {};
  return { entries, saved: savedTagsOf(marker, bookTags, storeTags), writers };
}

/**
 * Slice 806 A: the entries with their editions (table `book_editions`). Read on its own and never throws: a database without the table, a failed read or a body that is not an edition
 * leaves every book exactly as its meta.json says (an edition is also left out when it is newer than the listed version: its meta.json is not live yet).
 */
export async function withTableEditions(db: D1Database, entries: StoryEntry[], constraint: ReadConstraint = ReadFrom.AnyCopy): Promise<StoryEntry[]> {
  let rows: readonly Row[];
  try {
    const session = db.withSession(constraint);
    rows = (await session.prepare("SELECT book_id AS b, edition_id AS e, body FROM book_editions ORDER BY book_id, edition_id DESC").all<Row>()).results;
  } catch (error) {
    console.warn(`book editions: not read, the books are listed as their meta.json says (${error instanceof Error ? error.name : "error"})`);
    return entries;
  }
  return editionsPut(entries, rows);
}

/** The entries with the editions of `rows` (newest first per book) put on. Pure. */
export function editionsPut(entries: StoryEntry[], rows: readonly Row[]): StoryEntry[] {
  const byBook = new Map<string, Edition[]>();
  for (const row of rows) {
    const edition = editionOfRow(row);
    if (edition !== null) byBook.set(row["b"] as string, [...(byBook.get(row["b"] as string) ?? []), edition]);
  }
  return entries.map((entry) => {
    const editions = byBook.get(entry.id)?.sort((a, b) => (a.id < b.id ? 1 : a.id > b.id ? -1 : 0));
    return editions === undefined ? entry : { ...entry, editions };
  });
}

function editionOfRow(row: Row): Edition | null {
  try {
    return parseEdition(`edition-${row["e"] as string}.json`, JSON.parse(row["body"] as string));
  } catch {
    return null; // no-fallback: a stored body that is not an edition is skipped; the book is listed as its meta.json says
  }
}

/** One batch in one D1 session (read copies answer where switched on). Throws when the database does; an empty table is an error, never an empty store. */
export async function readTableList(db: D1Database, constraint: ReadConstraint = ReadFrom.AnyCopy): Promise<TableList> {
  const session = db.withSession(constraint);
  const answers = await session.batch<Row>(QUERIES.map((sql) => session.prepare(sql)));
  const list = tableListOf(answers.map((answer) => answer.results));
  if (list.entries.length === 0) throw new Error("the book tables hold no listed book");
  return list;
}

/** The books' tag candidates for the daily job: id and the date a book was added (`added_at`, else `added_on`). */
export async function readTagCandidates(db: D1Database): Promise<{ id: string; added: string | null }[]> {
  const { results } = await db.prepare("SELECT book_id AS id, COALESCE(NULLIF(added_at, ''), NULLIF(added_on, '')) AS added FROM books WHERE is_listed = 1").all<{ id: string; added: string | null }>();
  return results;
}

/** A stored entry has the fields the list and the Sonos tracks read (a deploy that changes them also bumps `SHARED_SCHEMA_VERSION`). */
export function isEntryShape(value: unknown): value is StoryEntry {
  const entry = value as Partial<StoryEntry> | null;
  if (typeof entry !== "object" || entry === null) return false;
  const meta = entry.meta as Partial<StoryMeta> | undefined;
  return typeof entry.id === "string" && typeof entry.version === "number" && typeof entry.hasCover === "boolean" && typeof meta === "object" && meta !== null && typeof meta.title === "string" && typeof meta.language === "string";
}

/** The kept list: its entries (tags and order as served) and when it was written. */
export interface ListFile {
  readonly at: number;
  readonly entries: readonly StoryEntry[];
}

/** The file's list, or null when it is missing, of an unreadable schema version, empty or broken. `currentOnly` also refuses the older readable one. Never throws. Any age is fine. */
export async function readListFile(bucket: R2Bucket, currentOnly = false): Promise<ListFile | null> {
  try {
    const object = await bucket.get(LIST_FILE_KEY);
    const body = object === null ? null : ((await object.json()) as { v?: unknown; at?: unknown; entries?: unknown; writers?: AuthorNames } | null);
    if (body === null || typeof body !== "object" || !(body.v === SHARED_SCHEMA_VERSION || (!currentOnly && body.v === KEPT_BEFORE_EDITIONS_VERSION)) || typeof body.at !== "number" || !Array.isArray(body.entries)) return null;
    return body.entries.length > 0 && body.entries.every(isEntryShape) ? { at: body.at, entries: carryWriterNames(body.entries, body.writers) } : null;
  } catch {
    return null; // no-fallback: an unreadable kept file is the same as none; the caller says so in its own line
  }
}

/** Whether the kept file exists (a head, not a read). A failed check says "missing", so the next write fills it. */
export async function listFileExists(bucket: R2Bucket): Promise<boolean> {
  try {
    return (await bucket.head(LIST_FILE_KEY)) !== null;
  } catch {
    return false; // no-fallback: unknown counts as missing, and writing it again is harmless
  }
}

/** Writes the finished list as the kept file; only a non-empty list is ever written. Never throws; one log line on failure. */
export async function writeListFile(bucket: R2Bucket, entries: readonly StoryEntry[], now: number = Date.now()): Promise<boolean> {
  if (entries.length === 0) return false;
  try {
    await bucket.put(LIST_FILE_KEY, JSON.stringify({ v: SHARED_SCHEMA_VERSION, at: now, entries, writers: writerNamesOf(entries) }), { httpMetadata: { contentType: JSON_TYPE } });
    return true;
  } catch (error) {
    console.warn(`book list: the kept file was not written (${error instanceof Error ? error.name : "error"})`);
    return false;
  }
}
