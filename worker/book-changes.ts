// Slice 789 part B2: the date of a change for EVERY reader, written by each writer of the book tables (table `book_changes`, reader_schema 0; worker/schema/books.sql).
// A leaf file (it imports nothing from the worker), so the daily tags job can use it. The writers:
//   the book update and a removal -> `reconcileChanges` (from books.updated_at, the time the bucket read began, Slice 789 decision 13), run by book-sync.ts;
//   the daily tags -> `stampBooks` (store-tags.ts); a writer's names -> `STAMP_WRITER_BOOKS_SQL` (tools/dino/authors/author-names.mjs); a paperback -> `STAMP_BOOK_SQL` (tools/dino/paperbacks/paperbacks.mjs).
// A write here never throws and never changes what the books hold: a database without the table is one log line, and a book with no row is still dated by books.updated_at when the books API reads it.
// Times are ISO 8601 UTC ending in Z, so they compare as text.

export const EVERY_READER = 0;

const NEWER_ONLY = "WHERE excluded.changed_at > book_changes.changed_at";
const UPSERT = `ON CONFLICT (book_id, reader_schema) DO UPDATE SET changed_at = excluded.changed_at ${NEWER_ONLY}`;

/** Every book's change for every reader from the time its row in `books` was last written (a book update, a removal, or a row that predates the date tables). Idempotent; only a newer time is written. */
export const RECONCILE_SQL = `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT book_id, ${EVERY_READER}, updated_at FROM books WHERE true ${UPSERT}`;

/** The books of a JSON list of ids (?2) stamped at a time (?1): the daily tags use it. */
export const STAMP_BOOKS_SQL = `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT b.book_id, ${EVERY_READER}, ?1 FROM books b WHERE b.book_id IN (SELECT value FROM json_each(?2)) ${UPSERT}`;

// The SQL a tool adds to its own write, so a hand-made change is dated too. Times come from SQLite, in the same shape as the Worker's.
const NOW_SQL = "strftime('%Y-%m-%dT%H:%M:%fZ', 'now')";
/** One book (`?` is its id). */
export const STAMP_BOOK_SQL = `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT book_id, ${EVERY_READER}, ${NOW_SQL} FROM books WHERE book_id = ? ${UPSERT}`;
/** Every book of one writer (`?` is the writer's name, letter case ignored). */
export const STAMP_WRITER_BOOKS_SQL = `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT ba.book_id, ${EVERY_READER}, ${NOW_SQL} FROM book_authors ba JOIN authors a ON a.author_id = ba.author_id WHERE a.name = ? COLLATE NOCASE ${UPSERT}`;

function errorName(error: unknown): string {
  return error instanceof Error ? error.name : "error";
}

/** Gives every book its date for every reader from `books.updated_at`. Never throws. */
export async function reconcileChanges(db: D1Database): Promise<void> {
  try {
    await db.prepare(RECONCILE_SQL).run();
  } catch (error) {
    console.warn(`book changes: the book dates were not written (${errorName(error)})`);
  }
}

/** Stamps the books (every reader) at `stamp`: the daily tags. Never throws. */
export async function stampBooks(db: D1Database, ids: readonly string[], stamp: string): Promise<void> {
  if (ids.length === 0) return;
  try {
    await db.prepare(STAMP_BOOKS_SQL).bind(stamp, JSON.stringify(ids)).run();
  } catch (error) {
    console.warn(`book changes: the tag change was not dated (${errorName(error)})`);
  }
}
