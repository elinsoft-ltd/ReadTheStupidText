// Slice 776 part A1: the name of each original writer in each language (table `author_names`, worker/schema/books.sql), read for the list.
// The names live only in the database: the tool tools/dino/authors/author-names.mjs writes them (skill author-names). A bad row is dropped
// alone, so it never removes a book or breaks the list. A book's own rows never rebuild `author_names` (book-tables.ts): only the tool does.

const LANGUAGE_CODE = /^[a-z]{2,3}$/;
const MAX_NAME_LENGTH = 100;

/** A row of the list's query: the writer's name as the book lists it (`n`), the language (`l`) and the name in that language (`t`). */
export interface AuthorNameRow {
  readonly n: string;
  readonly l: string;
  readonly t: string;
}

/** A writer's name in each language, by the writer's own (original) name. */
export type AuthorNames = Readonly<Record<string, Readonly<Record<string, string>>>>;

/** The one query, run once for all listed books: every name of every writer a listed book has, with the book. */
export const AUTHOR_NAMES_SQL =
  "SELECT ba.book_id AS b, a.name AS n, an.language_code AS l, an.name AS t FROM book_authors ba JOIN authors a ON a.author_id = ba.author_id JOIN author_names an ON an.author_id = a.author_id " +
  "WHERE ba.book_id IN (SELECT book_id FROM books WHERE is_listed = 1) ORDER BY ba.book_id, ba.position, an.language_code";

/**
 * The names of the writers no listed book has: a new writer's names are added before the first book is published. The list carries them in its
 * top-level `writerNames` (old apps ignore it), which the publish check and the tool's read-back use.
 */
export const OTHER_WRITER_NAMES_SQL =
  "SELECT a.name AS n, an.language_code AS l, an.name AS t FROM authors a JOIN author_names an ON an.author_id = a.author_id " +
  "WHERE a.author_id NOT IN (SELECT ba.author_id FROM book_authors ba JOIN books b ON b.book_id = ba.book_id WHERE b.is_listed = 1) ORDER BY a.name, an.language_code";

function usable(row: AuthorNameRow): boolean {
  return typeof row.n === "string" && row.n !== "" && LANGUAGE_CODE.test(String(row.l)) && typeof row.t === "string" && row.t.trim() !== "" && row.t.length <= MAX_NAME_LENGTH;
}

/** The names of one book's writers (writer to language to name), or null when none has a usable name: the key is then absent from the list, old apps ignore it and a new app uses the one name. */
export function authorNamesOf(rows: readonly AuthorNameRow[]): AuthorNames | null {
  const names: Record<string, Record<string, string>> = {};
  for (const row of rows.filter(usable)) (names[row.n] ??= {})[row.l] = row.t.trim();
  return Object.keys(names).length > 0 ? names : null;
}
