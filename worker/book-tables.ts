// Slice 786 part A: one book of the bucket as table rows, and the statements that write them (worker/schema/books.sql).
// Every statement reads its rows from one JSON text bound as a single parameter (json_each), so the number of statements stays the same
// whatever the number of books or languages, and no statement meets D1's limit on bound parameters. The rows of a book are a plain
// object; its hash (`source_hash`) says whether the tables still hold what the bucket holds.

import { BUNDLES, SUBSCRIPTION_PRODUCTS, printProductOf } from "./products.ts";
import { offersHd, offersPreview, offersQuick, priceOf } from "./stories.ts";
import type { AudioPackInfo, StoryEntry } from "./stories.ts";

export const TRADITIONAL_AUTHOR = "traditional";
const AUTHOR_SEPARATOR = /\s*&\s*/;
const MAX_INSIDE_PICTURES = 3;

export const ProductKind = { Book: "book", Bundle: "bundle", Print: "print", Plan: "plan" } as const;

/** What the tables already know: the closed lists, read from the database. A language or theme outside them is logged and skipped. */
export interface KnownLists {
  readonly languages: ReadonlySet<string>;
  readonly themes: ReadonlySet<string>;
}

export interface BookRows {
  readonly book: Record<string, string | number | null>;
  readonly texts: readonly Record<string, string | null>[];
  readonly authors: readonly string[];
  readonly themes: readonly string[];
  readonly sounds: readonly Record<string, string | number | null>[];
  readonly olderReaders: readonly Record<string, string | number>[];
  readonly products: readonly { readonly id: string; readonly kind: string; readonly group: string | null }[];
}

/** The writers of a book, in order: `authors` as listed, else the combined line split at "&"; "Traditional" is nobody; repeats (any case) dropped. */
export function authorsOf(entry: StoryEntry): string[] {
  const listed = entry.meta.authors ?? (entry.meta.author === null ? [] : entry.meta.author.split(AUTHOR_SEPARATOR));
  const seen = new Set<string>();
  return listed.map((name) => name.trim()).filter((name) => {
    const key = name.toLowerCase();
    if (name === "" || key === TRADITIONAL_AUTHOR || seen.has(key)) return false;
    seen.add(key);
    return true;
  });
}

function textLanguages(entry: StoryEntry): string[] {
  const { titles, blurbs, creditsByLanguage, language } = entry.meta;
  return [...new Set([language, ...Object.keys(titles ?? {}), ...Object.keys(blurbs ?? {}), ...Object.keys(creditsByLanguage ?? {})])];
}

function textsOf(entry: StoryEntry, known: KnownLists): Record<string, string | null>[] {
  const { meta } = entry;
  const rows = [];
  for (const language of textLanguages(entry)) {
    if (!known.languages.has(language)) {
      console.log(`book tables: text language skipped (not in languages): ${language}`);
      continue;
    }
    const own = language === meta.language;
    rows.push({ b: entry.id, l: language, t: meta.titles?.[language] ?? (own ? meta.title : null), d: meta.blurbs?.[language] ?? null, c: meta.creditsByLanguage?.[language] ?? (own ? meta.credits : null) });
  }
  return rows;
}

function themesOf(entry: StoryEntry, known: KnownLists): string[] {
  return entry.meta.themes.filter((theme) => {
    if (known.themes.has(theme)) return true;
    console.log(`book tables: theme skipped (not in themes): ${theme}`);
    return false;
  });
}

function soundRow(entry: StoryEntry, language: string, pack: AudioPackInfo): Record<string, string | number | null> {
  const previews = entry.heldPreviewAudio?.[language] ?? [];
  return { b: entry.id, l: language, v: pack.version, bytes: pack.bytes, reader: pack["Schema-version"] ?? null, secs: pack.listenSeconds ?? null, take: pack.listenTake ?? null, preview: previews.includes(pack.version) ? 1 : 0 };
}

function soundsOf(entry: StoryEntry, known: KnownLists): { sounds: Record<string, string | number | null>[]; olderReaders: Record<string, string | number>[] } {
  const sounds = [];
  const olderReaders = [];
  for (const [language, pack] of Object.entries(entry.audio ?? {})) {
    if (!known.languages.has(language)) {
      console.log(`book tables: sound language skipped (not in languages): ${language}`);
      continue;
    }
    sounds.push(soundRow(entry, language, pack));
    for (const reader of pack["Compatibility-Schema-Versions"] ?? []) olderReaders.push({ b: entry.id, l: language, r: reader });
  }
  return { sounds, olderReaders };
}

/** The products that unlock this book (not the subscriptions: they unlock every paid book and have no row per book). */
function productsOf(entry: StoryEntry): BookRows["products"] {
  const { meta } = entry;
  // Slice 786 B (review): a free book keeps its own product id too (every shipped meta carries one, and the list sends it); it has no bundle or print product.
  const own = meta.productId === null ? [] : [{ id: meta.productId, kind: ProductKind.Book, group: priceOf(meta).priceGroup }];
  if (meta.access !== "paid") return own;
  const bundles = Object.entries(BUNDLES).filter(([, books]) => books.includes(entry.id)).map(([id]) => ({ id, kind: ProductKind.Bundle, group: null }));
  const print = printProductOf(meta.productId);
  return [...own, ...bundles, ...(print === null ? [] : [{ id: print, kind: ProductKind.Print, group: null }])];
}

function bookOf(entry: StoryEntry): Record<string, string | number | null> {
  const { meta } = entry;
  return {
    id: entry.id, lang: meta.language, ageMin: meta.ageMin, ageMax: meta.ageMax, access: meta.access, authorLine: meta.author,
    version: entry.version, format: meta.schemaVersion, pages: meta.pageCount, minutes: meta.minutes,
    std: meta.bytes, hd: offersHd(entry) ? meta.hdBytes : null, quick: offersQuick(entry) ? meta.quickBytes : null, preview: offersPreview(entry) ? 1 : 0,
    addedAt: meta.addedAt, addedOn: meta.added, cover: entry.hasCover ? 1 : 0, inside: Math.min(new Set(entry.heldInside ?? []).size, MAX_INSIDE_PICTURES),
  };
}

/** The rows of one book, or null when its own language is not in `languages` (logged; the book is then left as it is). */
export function bookRowsOf(entry: StoryEntry, known: KnownLists): BookRows | null {
  if (!known.languages.has(entry.meta.language)) {
    console.log(`book tables: book skipped, its language is not in languages: ${entry.meta.language}`);
    return null;
  }
  const { sounds, olderReaders } = soundsOf(entry, known);
  return { book: bookOf(entry), texts: textsOf(entry, known), authors: authorsOf(entry), themes: themesOf(entry, known), sounds, olderReaders, products: productsOf(entry) };
}

/** SHA-256 (hex) of a book's rows: the book is written again only when it changes. */
export async function sourceHashOf(rows: BookRows): Promise<string> {
  const bytes = new TextEncoder().encode(JSON.stringify(rows));
  const digest = await crypto.subtle.digest("SHA-256", bytes);
  return [...new Uint8Array(digest)].map((byte) => byte.toString(16).padStart(2, "0")).join("");
}

/** A book ready to write: its rows and their hash. */
export interface BookWrite {
  readonly rows: BookRows;
  readonly hash: string;
}

/** The subscription products: they unlock every paid book, so they are rows of `products` and have none in `product_books`. */
export const PLAN_PRODUCTS = SUBSCRIPTION_PRODUCTS.map((id) => ({ id, kind: ProductKind.Plan, group: null }));

const GUARD = "b.updated_at = ?1";
const JSON_FIELD = (name: string): string => `json_extract(j.value, '$.${name}')`;

const SQL = {
  ageRanges: `INSERT INTO age_ranges (age_min, age_max) SELECT DISTINCT ${JSON_FIELD("ageMin")}, ${JSON_FIELD("ageMax")} FROM json_each(?2) j WHERE ${JSON_FIELD("ageMin")} IS NOT NULL ON CONFLICT DO NOTHING`,
  authors: "INSERT INTO authors (name) SELECT DISTINCT j.value FROM json_each(?2) j WHERE true ON CONFLICT (name) DO NOTHING",
  // A book's product is written only when this run's stamp holds the book's row (a later read's product is never overwritten); a plan has no book (`b` null) and is always written.
  products: `INSERT INTO products (product_id, kind, price_group) SELECT ${JSON_FIELD("id")}, ${JSON_FIELD("kind")}, ${JSON_FIELD("group")} FROM json_each(?2) j
    WHERE ${JSON_FIELD("b")} IS NULL OR EXISTS (SELECT 1 FROM books b WHERE b.book_id = ${JSON_FIELD("b")} AND ${GUARD})
    ON CONFLICT (product_id) DO UPDATE SET kind = excluded.kind, price_group = excluded.price_group`,
  // The older read never overwrites a newer one: a row written by a read that started later (a larger updated_at) stays as it is.
  books: `INSERT INTO books (book_id, original_language, age_range_id, access, author_line, version, format_version, page_count, minutes, standard_bytes, hd_bytes, quick_bytes, has_preview, added_at, added_on, has_cover, inside_pictures, is_listed, source_hash, updated_at)
    SELECT ${JSON_FIELD("id")}, ${JSON_FIELD("lang")}, (SELECT a.age_range_id FROM age_ranges a WHERE a.age_min = ${JSON_FIELD("ageMin")} AND a.age_max = ${JSON_FIELD("ageMax")}), ${JSON_FIELD("access")}, ${JSON_FIELD("authorLine")}, ${JSON_FIELD("version")}, ${JSON_FIELD("format")}, ${JSON_FIELD("pages")}, ${JSON_FIELD("minutes")}, ${JSON_FIELD("std")}, ${JSON_FIELD("hd")}, ${JSON_FIELD("quick")}, ${JSON_FIELD("preview")}, ${JSON_FIELD("addedAt")}, ${JSON_FIELD("addedOn")}, ${JSON_FIELD("cover")}, ${JSON_FIELD("inside")}, 1, ${JSON_FIELD("hash")}, ?1
    FROM json_each(?2) j WHERE true
    ON CONFLICT (book_id) DO UPDATE SET original_language = excluded.original_language, age_range_id = excluded.age_range_id, access = excluded.access, author_line = excluded.author_line, version = excluded.version, format_version = excluded.format_version, page_count = excluded.page_count, minutes = excluded.minutes, standard_bytes = excluded.standard_bytes, hd_bytes = excluded.hd_bytes, quick_bytes = excluded.quick_bytes, has_preview = excluded.has_preview, added_at = excluded.added_at, added_on = excluded.added_on, has_cover = excluded.has_cover, inside_pictures = excluded.inside_pictures, is_listed = 1, source_hash = excluded.source_hash, updated_at = excluded.updated_at
    WHERE books.updated_at <= excluded.updated_at`,
  delist: "UPDATE books SET is_listed = 0, updated_at = ?1 WHERE is_listed = 1 AND updated_at <= ?1 AND book_id NOT IN (SELECT value FROM json_each(?2))",
} as const;

/** Children of a book that the book's own rows rebuild; never `author_names` or `paperbacks`, which hold facts that exist nowhere else. */
const CHILD_TABLES = ["book_sound_older_readers", "book_sound_versions", "book_texts", "book_authors", "book_themes", "product_books"] as const;

const INSERTS: Readonly<Record<string, string>> = {
  book_texts: `INSERT INTO book_texts (book_id, language_code, title, blurb, credit_line) SELECT ${JSON_FIELD("b")}, ${JSON_FIELD("l")}, ${JSON_FIELD("t")}, ${JSON_FIELD("d")}, ${JSON_FIELD("c")} FROM json_each(?2) j JOIN books b ON b.book_id = ${JSON_FIELD("b")} AND ${GUARD}`,
  book_authors: `INSERT INTO book_authors (book_id, author_id, position) SELECT ${JSON_FIELD("b")}, a.author_id, ${JSON_FIELD("p")} FROM json_each(?2) j JOIN books b ON b.book_id = ${JSON_FIELD("b")} AND ${GUARD} JOIN authors a ON a.name = ${JSON_FIELD("n")}`,
  book_themes: `INSERT INTO book_themes (book_id, theme_code, position) SELECT ${JSON_FIELD("b")}, ${JSON_FIELD("t")}, ${JSON_FIELD("p")} FROM json_each(?2) j JOIN books b ON b.book_id = ${JSON_FIELD("b")} AND ${GUARD}`,
  book_sound_versions: `INSERT INTO book_sound_versions (book_id, language_code, version, bytes, reader_version, listen_seconds, listen_take, has_preview) SELECT ${JSON_FIELD("b")}, ${JSON_FIELD("l")}, ${JSON_FIELD("v")}, ${JSON_FIELD("bytes")}, ${JSON_FIELD("reader")}, ${JSON_FIELD("secs")}, ${JSON_FIELD("take")}, ${JSON_FIELD("preview")} FROM json_each(?2) j JOIN books b ON b.book_id = ${JSON_FIELD("b")} AND ${GUARD}`,
  book_sound_older_readers: `INSERT INTO book_sound_older_readers (book_id, language_code, reader_version) SELECT ${JSON_FIELD("b")}, ${JSON_FIELD("l")}, ${JSON_FIELD("r")} FROM json_each(?2) j JOIN books b ON b.book_id = ${JSON_FIELD("b")} AND ${GUARD}`,
  product_books: `INSERT INTO product_books (product_id, book_id) SELECT ${JSON_FIELD("p")}, ${JSON_FIELD("b")} FROM json_each(?2) j JOIN books b ON b.book_id = ${JSON_FIELD("b")} AND ${GUARD}`,
};

type Row = Record<string, unknown>;

function childRows(table: string, writes: readonly BookWrite[]): Row[] {
  const rows = writes.map(({ rows: book }) => book);
  const id = (book: BookRows): string => String(book.book["id"]);
  switch (table) {
    case "book_texts": return rows.flatMap((book) => book.texts);
    case "book_authors": return rows.flatMap((book) => book.authors.map((n, p) => ({ b: id(book), n, p })));
    case "book_themes": return rows.flatMap((book) => book.themes.map((t, p) => ({ b: id(book), t, p })));
    case "book_sound_versions": return rows.flatMap((book) => book.sounds);
    case "book_sound_older_readers": return rows.flatMap((book) => book.olderReaders);
    default: return rows.flatMap((book) => book.products.map((product) => ({ p: product.id, b: id(book) })));
  }
}

/**
 * The statements of one update, to run as one D1 batch (one transaction): the shared rows first (age ranges, writers, products), then the
 * changed books (each only when no later read wrote it), then their children rebuilt, then the delisting of books that are gone.
 * `stamp` is the time the bucket read STARTED; `seenIds` is every book that read found.
 */
export function updateStatements(db: D1Database, stamp: string, changed: readonly BookWrite[], seenIds: readonly string[]): D1PreparedStatement[] {
  const ids = JSON.stringify(changed.map(({ rows }) => rows.book["id"]));
  const bookRows = changed.map(({ rows, hash }) => ({ ...rows.book, hash }));
  const products = [...PLAN_PRODUCTS.map((plan) => ({ ...plan, b: null })), ...changed.flatMap(({ rows }) => rows.products.map((product) => ({ ...product, b: rows.book["id"] })))];
  const names = [...new Set(changed.flatMap(({ rows }) => rows.authors))];
  const run = (sql: string, json: unknown): D1PreparedStatement => db.prepare(sql).bind(stamp, JSON.stringify(json));
  const guardedIds = `book_id IN (SELECT b.book_id FROM books b WHERE ${GUARD} AND b.book_id IN (SELECT value FROM json_each(?2)))`;
  return [
    run(SQL.ageRanges, bookRows),
    run(SQL.authors, names),
    run(SQL.books, bookRows),
    run(SQL.products, products), // after the books: it reads which books this run's stamp holds
    run(SQL.delist, seenIds),
    ...CHILD_TABLES.map((table) => db.prepare(`DELETE FROM ${table} WHERE ${guardedIds}`).bind(stamp, ids)),
    ...[...CHILD_TABLES].reverse().map((table) => run(INSERTS[table] as string, childRows(table, changed))),
  ];
}
