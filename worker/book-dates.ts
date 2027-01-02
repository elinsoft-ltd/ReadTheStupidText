// Slice 789 part B2: when each book, and each of its files, last changed for a reader schema (tables `book_changes` and `book_file_dates`, worker/schema/books.sql).
// The books API (books-api.ts) reads them; the phone compares dates for "different", never "newer" (decision 14). This file derives the dates of the FILES per reader schema (after the book update,
// book-sync.ts); the date of a change for every reader is written by each writer through book-changes.ts. A date write never throws and never changes what the books themselves hold: a database without these tables is one log line, and the list still has its dates because a book with no row
// is dated by books.updated_at (books-api.ts `readDates`). Times are ISO 8601 UTC ending in Z, so they compare as text.

import { neededSchemas } from "./book-editions.ts";
import { entryForReaders, offersHd, offersPreview, offersQuick, offeredPreviewAudio, readersPlanFor } from "./stories.ts";
import type { StoryEntry } from "./stories.ts";
import { storyCoverKey } from "./download-keys.mjs";

/** Rows per statement: the JSON text stays far under D1's limits on a statement's size. */
const ROWS_PER_STATEMENT = 400;
const STATEMENTS_PER_BATCH = 20;
const COVER_HEAD_LANES = 8;

export const FileKind = { Cover: "cover", Book: "book", BookHd: "book_hd", BookQuick: "book_quick", Preview: "preview", Sound: "sound", PreviewSound: "preview_sound" } as const;
export const insideKind = (number: number): string => `inside_${number}`;

/** One file of a book as a reader schema gets it. `signature` says which file; a date moves only when it, the size or the format differs. */
export interface FileRow {
  readonly kind: string;
  readonly language: string;
  readonly signature: string;
  readonly bytes: number | null;
  readonly format: number | null;
}

const versionSignature = (version: number): string => `v${version}`;

function bookFiles(entry: StoryEntry): FileRow[] {
  const signature = versionSignature(entry.version);
  const format = entry.meta.schemaVersion;
  const rows: FileRow[] = [{ kind: FileKind.Book, language: "", signature, bytes: entry.meta.bytes, format }];
  if (offersHd(entry)) rows.push({ kind: FileKind.BookHd, language: "", signature, bytes: entry.meta.hdBytes, format });
  if (offersQuick(entry)) rows.push({ kind: FileKind.BookQuick, language: "", signature, bytes: entry.meta.quickBytes, format });
  if (offersPreview(entry)) rows.push({ kind: FileKind.Preview, language: "", signature, bytes: null, format });
  return rows;
}

function soundFiles(entry: StoryEntry): FileRow[] {
  const packs = Object.entries(entry.audio ?? {});
  const previews = new Set(Object.keys(offeredPreviewAudio(entry, "")));
  const sounds = packs.map(([language, pack]): FileRow => ({ kind: FileKind.Sound, language, signature: versionSignature(pack.version), bytes: pack.bytes, format: pack["Schema-version"] ?? 1 }));
  const previewSounds = packs.filter(([language]) => previews.has(language)).map(([language, pack]): FileRow => ({ kind: FileKind.PreviewSound, language, signature: versionSignature(pack.version), bytes: null, format: pack["Schema-version"] ?? 1 }));
  return [...sounds, ...previewSounds];
}

/** The files of a book as the schema's copy of it has them (a book that needs a newer app has none). `coverSignature` is the cover's own marker. */
export function fileRowsOf(entry: StoryEntry, coverSignature: string): FileRow[] {
  if (entry.needsNewerApp === true) return [];
  const cover: FileRow[] = entry.hasCover ? [{ kind: FileKind.Cover, language: "", signature: coverSignature, bytes: null, format: null }] : [];
  const inside = (entry.heldInside ?? []).map((number): FileRow => ({ kind: insideKind(number), language: "", signature: versionSignature(entry.version), bytes: null, format: null }));
  return [...cover, ...bookFiles(entry), ...inside, ...soundFiles(entry)];
}

/** A stored row: a file row and where it belongs. */
interface StoredRow extends FileRow {
  readonly book: string;
  readonly schema: number;
}

const keyOf = (book: string, schema: number, kind: string, language: string): string => `${book}|${schema}|${kind}|${language}`;

/** What one reader schema's derivation writes: the rows that are new or differ, the rows that are gone, and the books touched (any row changed or gone). */
export interface DateChanges {
  readonly upserts: { b: string; s: number; k: string; l: string; sig: string; bytes: number | null; fmt: number | null }[];
  readonly deletes: { b: string; s: number; k: string; l: string }[];
  readonly touched: { b: string; s: number }[];
}

const SAME = (stored: StoredRow, row: FileRow): boolean => stored.signature === row.signature && stored.bytes === row.bytes && stored.format === row.format;

/** Pure: compares the files each book has now, for one schema, with the stored rows of that schema. */
export function diffDates(schema: number, wanted: ReadonlyMap<string, readonly FileRow[]>, stored: ReadonlyMap<string, StoredRow>): DateChanges {
  const upserts: DateChanges["upserts"] = [];
  const deletes: DateChanges["deletes"] = [];
  const touched = new Set<string>();
  const seen = new Set<string>();
  for (const [book, rows] of wanted) {
    for (const row of rows) {
      const key = keyOf(book, schema, row.kind, row.language);
      seen.add(key);
      const held = stored.get(key);
      if (held !== undefined && SAME(held, row)) continue;
      upserts.push({ b: book, s: schema, k: row.kind, l: row.language, sig: row.signature, bytes: row.bytes, fmt: row.format });
      touched.add(book);
    }
  }
  for (const [key, held] of stored) {
    if (held.schema !== schema || seen.has(key) || !wanted.has(held.book)) continue; // a book not in this read (unreadable folder) keeps its rows
    deletes.push({ b: held.book, s: schema, k: held.kind, l: held.language });
    touched.add(held.book);
  }
  return { upserts, deletes, touched: [...touched].map((b) => ({ b, s: schema })) };
}

const UPSERT_FILES_SQL = `INSERT INTO book_file_dates (book_id, reader_schema, kind, language_code, signature, bytes, format, changed_at)
  SELECT json_extract(j.value, '$.b'), json_extract(j.value, '$.s'), json_extract(j.value, '$.k'), json_extract(j.value, '$.l'), json_extract(j.value, '$.sig'), json_extract(j.value, '$.bytes'), json_extract(j.value, '$.fmt'), ?1
  FROM json_each(?2) j JOIN books b ON b.book_id = json_extract(j.value, '$.b') WHERE true
  ON CONFLICT (book_id, reader_schema, kind, language_code) DO UPDATE SET signature = excluded.signature, bytes = excluded.bytes, format = excluded.format, changed_at = excluded.changed_at
  WHERE excluded.changed_at >= book_file_dates.changed_at`;
const DELETE_FILES_SQL = `DELETE FROM book_file_dates WHERE EXISTS (SELECT 1 FROM json_each(?1) j WHERE json_extract(j.value, '$.b') = book_file_dates.book_id AND json_extract(j.value, '$.s') = book_file_dates.reader_schema
  AND json_extract(j.value, '$.k') = book_file_dates.kind AND json_extract(j.value, '$.l') = book_file_dates.language_code)`;
const TOUCH_SQL = `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT json_extract(j.value, '$.b'), json_extract(j.value, '$.s'), ?1 FROM json_each(?2) j
  JOIN books b ON b.book_id = json_extract(j.value, '$.b') WHERE true
  ON CONFLICT (book_id, reader_schema) DO UPDATE SET changed_at = excluded.changed_at WHERE excluded.changed_at > book_changes.changed_at`;

const chunks = <T>(items: readonly T[]): T[][] => Array.from({ length: Math.ceil(items.length / ROWS_PER_STATEMENT) }, (_unused, index) => items.slice(index * ROWS_PER_STATEMENT, (index + 1) * ROWS_PER_STATEMENT));

/** The statements that write `changes` at `stamp`. */
export function dateStatements(db: D1Database, changes: DateChanges, stamp: string): D1PreparedStatement[] {
  return [
    ...chunks(changes.upserts).map((rows) => db.prepare(UPSERT_FILES_SQL).bind(stamp, JSON.stringify(rows))),
    ...chunks(changes.deletes).map((rows) => db.prepare(DELETE_FILES_SQL).bind(JSON.stringify(rows))),
    ...chunks(changes.touched).map((rows) => db.prepare(TOUCH_SQL).bind(stamp, JSON.stringify(rows))),
  ];
}

async function runInBatches(db: D1Database, statements: readonly D1PreparedStatement[]): Promise<void> {
  for (let index = 0; index < statements.length; index += STATEMENTS_PER_BATCH) await db.batch(statements.slice(index, index + STATEMENTS_PER_BATCH) as D1PreparedStatement[]);
}

function errorName(error: unknown): string {
  return error instanceof Error ? error.name : "error";
}

interface CoverBucket {
  head(key: string): Promise<{ etag?: string; size?: number; uploaded?: Date } | null>;
}

/** The cover's own marker (its etag, else its upload time, else its size), by book; a book whose cover could not be read has none (its stored marker is kept). Never throws. */
export async function coverMarkers(bucket: CoverBucket, entries: readonly StoryEntry[]): Promise<Map<string, string>> {
  const markers = new Map<string, string>();
  const withCover = entries.filter((entry) => entry.hasCover);
  const lane = async (start: number): Promise<void> => {
    for (let index = start; index < withCover.length; index += COVER_HEAD_LANES) {
      const entry = withCover[index] as StoryEntry;
      try {
        const head = await bucket.head(storyCoverKey(entry.id));
        const marker = head === null ? null : (head.etag ?? (head.uploaded === undefined ? null : String(head.uploaded.getTime())) ?? (head.size === undefined ? null : `size${head.size}`));
        if (marker !== null) markers.set(entry.id, `c${marker}`);
      } catch {
        // no-fallback: an unreadable cover keeps its stored marker; the next run looks again
      }
    }
  };
  await Promise.all(Array.from({ length: Math.min(COVER_HEAD_LANES, withCover.length) }, (_unused, start) => lane(start)));
  return markers;
}

async function storedRows(db: D1Database): Promise<Map<string, StoredRow>> {
  const { results } = await db.prepare("SELECT book_id AS book, reader_schema AS schema, kind, language_code AS language, signature, bytes, format FROM book_file_dates").all<StoredRow>();
  return new Map(results.map((row) => [keyOf(row.book, row.schema, row.kind, row.language), row]));
}

function wantedFiles(entries: readonly StoryEntry[], schema: number, markers: ReadonlyMap<string, string>, stored: ReadonlyMap<string, StoredRow>): Map<string, FileRow[]> {
  const wanted = new Map<string, FileRow[]>();
  for (const entry of entries) {
    const given = entryForReaders(entry, [schema], true)[0];
    if (given === undefined) continue;
    const kept = stored.get(keyOf(entry.id, schema, FileKind.Cover, ""))?.signature;
    wanted.set(entry.id, fileRowsOf(given, markers.get(entry.id) ?? kept ?? versionSignature(entry.version)));
  }
  return wanted;
}

/**
 * Derives the file dates of the books the bucket read found, for every reader schema the minimums still allow (decisions 5 and 13 of Slice 806), and writes what differs at `stamp`
 * (the time that read began). Returns how many file rows it wrote or removed. Never throws: a database without the tables, or a refused write, is one log line.
 */
export async function deriveDates(db: D1Database, bucket: CoverBucket & Parameters<typeof readersPlanFor>[1], entries: readonly StoryEntry[], stamp: string): Promise<number> {
  try {
    const schemas = neededSchemas(await readersPlanFor(entries, bucket));
    const stored = await storedRows(db);
    const markers = await coverMarkers(bucket, entries);
    const changes = schemas.map((schema) => diffDates(schema, wantedFiles(entries, schema, markers, stored), stored));
    const statements = changes.flatMap((change) => dateStatements(db, change, stamp));
    await runInBatches(db, statements);
    return changes.reduce((sum, change) => sum + change.upserts.length + change.deletes.length, 0);
  } catch (error) {
    console.warn(`book dates: the file dates were not written, the books are as they were (${errorName(error)})`);
    return 0;
  }
}

