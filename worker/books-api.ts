// Slice 789 part B: the books API the phone's database is filled from (docs/plan/slices/789-dino-book-database-on-the-phone.md).
//   GET /api/books?schema=&language=&limit=&skip=&modified-after=   one page of books (decisions 2, 3, 4, 8, 12, 16, 17, 19)
//   GET /api/books/<id>/cover | file | sound | preview | preview-sound | inside-<n>   ?schema= (and ?language=, ?size=)   (decision 5, Slice 806)
// The list is the books the tables hold, as the request's reader schema gets them (the same choice as /api/stories, stories.ts `listForReader`: Slice 806 part A is reused, never written twice),
// with the dates of book-dates.ts and book-changes.ts. A file address has no version: it answers a 307 to today's versioned address of the file that schema can read, so the paid proof, resuming
// a download and the CDN for free files (Slice 570) are the story routes' own, unchanged. Neither answer is ever kept by a cache (`no-store`): a file address must not give an earlier file or another
// schema's file (B4). /api/stories is not touched by this file.

import { canRead, schemaRequestOf } from "./book-editions.ts";
import type { SchemaRequest } from "./book-editions.ts";
import { FileKind, fileRowsOf } from "./book-dates.ts";
import type { FileRow } from "./book-dates.ts";
import { CLIENT_HEADER, COPY_HEADER } from "./api-timing.ts";
import { entriesFromTables, entryReadBy, isAudioLanguage, listForReader, offeredPreviewAudio, offersHd, offersPreview, offersQuick, priceOf, readersPlanFor } from "./stories.ts";
import type { StoryEntry } from "./stories.ts";
import { printProductOf, productsUnlocking } from "./products.ts";
import { storyCoverKey, storyFolder } from "./download-keys.mjs";

export const BOOKS_API_PATH = "/api/books";
const BOOKS_PREFIX = "/api/books/";
const STORIES_PREFIX = "/api/stories/";
export const MAX_LIMIT = 100;
const MAX_SKIP = 1_000_000;
const MAX_LANGUAGES = 40;
const BOOK_ID = /^[0-9a-f]{32}$/;
const WHOLE_NUMBER = /^\d{1,7}$/;
const UTC_TIME = /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(\.\d{1,3})?Z$/;
const INSIDE_SEGMENT = /^inside-([1-3])$/;
const ENGLISH = "en";
const NO_STORE = "no-store";
const JSON_TYPE = "application/json";
const SIZES = ["standard", "hd", "quick"] as const;
const ALLOWED_METHODS = "GET, HEAD";
const HTTP_TEMPORARY_REDIRECT = 307;

export const Segment = { Cover: "cover", File: "file", Sound: "sound", Preview: "preview", PreviewSound: "preview-sound" } as const;
const SEGMENTS: readonly string[] = Object.values(Segment);

export interface BooksEnv {
  readonly DOWNLOADS?: R2Bucket;
  readonly STATS?: D1Database;
}

/** True for every path this module answers (after the `/dino` prefix is stripped). */
export function isBooksPath(pathname: string): boolean {
  return pathname === BOOKS_API_PATH || pathname.startsWith(BOOKS_PREFIX);
}

/** A 400 speaks, like the story routes' (`{"message": "<English sentence>"}`); every other error is the status alone. */
function badRequest(message: string): Response {
  return new Response(JSON.stringify({ message }), { status: 400, headers: { "Content-Type": JSON_TYPE, "Cache-Control": NO_STORE } });
}

function statusOnly(status: number, headers: Record<string, string> = {}): Response {
  return new Response(null, { status, headers: { "Cache-Control": NO_STORE, ...headers } });
}

type Checked<T> = { readonly ok: true; readonly value: T } | { readonly ok: false; readonly message: string };
const fail = (message: string): { ok: false; message: string } => ({ ok: false, message });

/** The `schema` of a request: a whole number from 1 to 99 or `latest`; absent or anything else is refused. */
export function parseSchema(url: URL): Checked<SchemaRequest> {
  const asked = schemaRequestOf(url);
  if (asked.kind === "none") return fail("schema is needed: a whole number from 1 to 99, or latest.");
  if (asked.kind === "invalid") return fail("Unknown schema. Use a whole number from 1 to 99, or latest.");
  return { ok: true, value: asked };
}

function parseLanguages(url: URL): Checked<string[]> {
  const text = url.searchParams.get("language");
  if (text === null || text === "") return fail("language is needed: one or more language codes, separated by commas.");
  const codes = [...new Set(text.split(",").map((code) => code.trim()))];
  if (codes.length > MAX_LANGUAGES || codes.some((code) => !isAudioLanguage(code))) return fail("Unknown language. Use known language codes separated by commas, for example en,fa.");
  return { ok: true, value: codes };
}

function parseWhole(url: URL, name: string, min: number, max: number, fallback: number): Checked<number> {
  const text = url.searchParams.get(name);
  if (text === null) return { ok: true, value: fallback };
  const value = WHOLE_NUMBER.test(text) ? Number(text) : NaN;
  return value >= min && value <= max ? { ok: true, value } : fail(`Bad ${name}. Use a whole number from ${min} to ${max}.`);
}

function parseAfter(url: URL): Checked<string | null> {
  const text = url.searchParams.get("modified-after");
  if (text === null) return { ok: true, value: null };
  const time = UTC_TIME.test(text) ? new Date(text) : null;
  return time === null || Number.isNaN(time.getTime()) ? fail("Bad modified-after. Use a UTC time such as 2027-01-02T10:00:00Z.") : { ok: true, value: time.toISOString() };
}

/** What one list request asks for. */
export interface BooksQuery {
  readonly schema: SchemaRequest;
  readonly languages: readonly string[];
  readonly limit: number;
  readonly skip: number;
  readonly modifiedAfter: string | null;
}

/** The parameters of a list request, checked: a wrong value is a 400 (`message` is its sentence). Filters of any kind do not exist (decision 4): any other parameter is ignored. */
export function parseBooksQuery(url: URL): Checked<BooksQuery> {
  const schema = parseSchema(url);
  const languages = parseLanguages(url);
  const limit = parseWhole(url, "limit", 1, MAX_LIMIT, MAX_LIMIT);
  const skip = parseWhole(url, "skip", 0, MAX_SKIP, 0);
  const after = parseAfter(url);
  for (const part of [schema, languages, limit, skip, after]) if (!part.ok) return part;
  return { ok: true, value: { schema: (schema as { value: SchemaRequest }).value, languages: (languages as { value: string[] }).value, limit: (limit as { value: number }).value, skip: (skip as { value: number }).value, modifiedAfter: (after as { value: string | null }).value } };
}

// ---- the dates ----

/** What the tables say about when things changed, for one reader schema. */
export interface DateRows {
  readonly updated: ReadonlyMap<string, { readonly at: string; readonly listed: boolean }>;
  readonly changes: ReadonlyMap<string, string>;
  readonly files: ReadonlyMap<string, string>;
}

const fileKey = (book: string, kind: string, language: string): string => `${book}|${kind}|${language}`;

async function rowsOf<T>(db: D1Database, sql: string, bind: readonly unknown[], what: string): Promise<T[]> {
  try {
    return (await db.prepare(sql).bind(...bind).all<T>()).results;
  } catch (error) {
    console.warn(`books api: ${what} not read, books are dated by their own rows (${error instanceof Error ? error.name : "error"})`);
    return []; // no-fallback: this IS the reported fallback; a book with no row is dated by books.updated_at
  }
}

/** The dates of every book for `schema`: its row in `books` is always read (a book with no date row is dated by it), the date tables when they exist. */
export async function readDates(db: D1Database, schema: number): Promise<DateRows> {
  const books = await db.prepare("SELECT book_id AS b, updated_at AS t, is_listed AS l FROM books").all<{ b: string; t: string; l: number }>();
  const changes = await rowsOf<{ b: string; t: string }>(db, "SELECT book_id AS b, MAX(changed_at) AS t FROM book_changes WHERE reader_schema IN (0, ?1) GROUP BY book_id", [schema], "book_changes");
  const files = await rowsOf<{ b: string; k: string; l: string; t: string }>(db, "SELECT book_id AS b, kind AS k, language_code AS l, changed_at AS t FROM book_file_dates WHERE reader_schema = ?1", [schema], "book_file_dates");
  return {
    updated: new Map(books.results.map((row) => [row.b, { at: row.t, listed: row.l === 1 }])),
    changes: new Map(changes.map((row) => [row.b, row.t])),
    files: new Map(files.map((row) => [fileKey(row.b, row.k, row.l), row.t])),
  };
}

/** A book's last change for the schema: the newest of its row in `books` and its date rows. */
export function changedAt(dates: DateRows, id: string): string {
  const own = dates.updated.get(id)?.at ?? "";
  const row = dates.changes.get(id) ?? "";
  return row > own ? row : own;
}

function fileDate(dates: DateRows, id: string, row: FileRow): string {
  return dates.files.get(fileKey(id, row.kind, row.language)) ?? changedAt(dates, id);
}

// ---- one book ----

type Json = Record<string, unknown>;

function pick<T>(map: Readonly<Record<string, T>> | null | undefined, keep: ReadonlySet<string>): Record<string, T> | undefined {
  if (map === null || map === undefined) return undefined;
  const kept = Object.entries(map).filter(([language]) => keep.has(language));
  return kept.length > 0 ? Object.fromEntries(kept) : undefined;
}

function textsOf(entry: StoryEntry, keep: ReadonlySet<string>): Json {
  const { meta } = entry;
  const own = meta.language;
  const titles = pick({ ...(meta.titles ?? {}), [own]: meta.title }, keep);
  const credits = pick({ ...(meta.creditsByLanguage ?? {}), ...(meta.credits === null ? {} : { [own]: meta.credits }) }, keep);
  const descriptions = pick(meta.blurbs, keep);
  return { titles, ...(descriptions === undefined ? {} : { descriptions }), ...(credits === undefined ? {} : { credits }) };
}

function authorsOf(entry: StoryEntry, keep: ReadonlySet<string>): Json[] {
  return (entry.meta.authors ?? []).map((name) => {
    const names = pick(entry.authorNames?.[name], keep);
    return names === undefined ? { name } : { name, names };
  });
}

function productsOf(entry: StoryEntry): Json {
  const { meta } = entry;
  const paid = meta.access === "paid";
  const price = priceOf(meta);
  return {
    access: meta.access, productId: meta.productId, unlockedBy: paid ? productsUnlocking(entry.id, meta.productId) : [], printProductId: paid ? printProductOf(meta.productId) : null,
    priceGroup: price.priceGroup, priceProductId: price.priceProductId,
  };
}

function fileJson(row: FileRow, date: string): Json {
  return { date, ...(row.bytes === null ? {} : { size: row.bytes }), ...(row.format === null ? {} : { format: row.format }) };
}

/**
 * Slice 806 D2: `needsNewerApp: true` on the sound of one language that was made for a later reader than the one asking and does not list it: the app then offers that book in its other languages and says "get the new
 * version" in this one. Added only: every other field stays as it was, and an app that does not know the mark ignores it. An older or unmarked sound carries nothing, and `latest` reads everything.
 */
function soundJson(entry: StoryEntry, row: FileRow, date: string, reader: number | null): Json {
  const pack = entry.audio?.[row.language];
  const later = reader !== null && pack !== undefined && (pack["Schema-version"] ?? 1) > reader && !canRead(pack, reader);
  return { ...fileJson(row, date), ...(later ? { needsNewerApp: true } : {}) };
}

/** The files of a book as the schema gets them: `cover`, `book`, `bookHd`, `bookQuick`, `preview`, `inside` (dates) and, for the asked languages only (decision 8), `sound` and `previewSound`. */
function filesOf(entry: StoryEntry, languages: ReadonlySet<string>, dates: DateRows, reader: number | null): Json {
  const files: Json = { sound: {}, previewSound: {}, inside: [] };
  const byKind: Record<string, string> = { [FileKind.Cover]: "cover", [FileKind.Book]: "book", [FileKind.BookHd]: "bookHd", [FileKind.BookQuick]: "bookQuick", [FileKind.Preview]: "preview" };
  for (const row of fileRowsOf(entry, "")) {
    const date = fileDate(dates, entry.id, row);
    if (byKind[row.kind] !== undefined) files[byKind[row.kind] as string] = fileJson(row, date);
    else if (row.kind === FileKind.Sound && languages.has(row.language)) (files["sound"] as Json)[row.language] = soundJson(entry, row, date, reader);
    else if (row.kind === FileKind.PreviewSound && languages.has(row.language)) (files["previewSound"] as Json)[row.language] = soundJson(entry, row, date, reader);
    else if (row.kind.startsWith("inside_")) (files["inside"] as Json[]).push({ date });
  }
  return files;
}

/** One book of the answer, for the asked languages and the asking `reader` (null for `latest`). A book that needs a newer app has its texts and facts and no files. */
export function bookJson(entry: StoryEntry, asked: readonly string[], dates: DateRows, reader: number | null): Json {
  const { meta } = entry;
  const keep = new Set([...asked, meta.language, ENGLISH]);
  const wantedSound = new Set(asked);
  const tags = (entry.tags ?? []).filter((tag) => tag !== "New"); // "New" is worked out on the phone from `addedAt` (decision 18)
  return {
    id: entry.id, originalLanguage: meta.language, ...textsOf(entry, keep), authorLine: meta.author, authors: authorsOf(entry, keep),
    ageMin: meta.ageMin, ageMax: meta.ageMax, pages: meta.pageCount, minutes: meta.minutes, themes: meta.themes, tags,
    ...productsOf(entry), addedAt: meta.addedAt, addedOn: meta.added, format: meta.schemaVersion,
    ...(entry.paperbacks === undefined ? {} : { paperbacks: pick(entry.paperbacks, keep) ?? {} }),
    soundLanguages: Object.keys(entry.audio ?? {}), ...(entry.needsNewerApp === true ? { needsNewerApp: true } : { files: filesOf(entry, wantedSound, dates, reader) }),
  };
}

// ---- the list ----

const orderKey = (entry: StoryEntry): string => entry.meta.addedAt ?? entry.meta.added ?? "";

/** The order of decision 17: date added, then id. */
export function byDateAddedThenId(a: StoryEntry, b: StoryEntry): number {
  const date = orderKey(a).localeCompare(orderKey(b));
  return date !== 0 ? date : a.id < b.id ? -1 : a.id > b.id ? 1 : 0;
}

/** The books of one read in answer order: the listed books (only the changed ones after a time), then the removed ones of the changes (decision 16), by id. */
export function sequenceOf(shown: readonly StoryEntry[], dates: DateRows, after: string | null): { readonly live: StoryEntry[]; readonly removed: string[] } {
  const live = [...shown].sort(byDateAddedThenId).filter((entry) => after === null || changedAt(dates, entry.id) > after);
  if (after === null) return { live, removed: [] };
  const removed = [...dates.updated].filter(([id, row]) => !row.listed && changedAt(dates, id) > after).map(([id]) => id).sort();
  return { live, removed };
}

/** The answer's body for one query over the books a reader schema gets. `asOf` is the time the read began. */
export function pageOf(shown: readonly StoryEntry[], dates: DateRows, query: BooksQuery, asOf: string): Json {
  const { live, removed } = sequenceOf(shown, dates, query.modifiedAfter);
  const all: (StoryEntry | string)[] = [...live, ...removed];
  const reader = query.schema.kind === "schema" ? query.schema.schema : null;
  const page = all.slice(query.skip, query.skip + query.limit).map((item) => (typeof item === "string" ? { id: item, removed: true } : bookJson(item, query.languages, dates, reader)));
  return { asOf, total: all.length, books: page };
}

function jsonAnswer(body: unknown, isHead: boolean): Response {
  const headers = { "Content-Type": JSON_TYPE, "Cache-Control": NO_STORE };
  return isHead ? new Response(null, { status: 200, headers }) : new Response(JSON.stringify(body), { status: 200, headers });
}

async function listBooks(request: Request, env: BooksEnv, clock: () => number): Promise<Response> {
  const asOf = new Date(clock()).toISOString(); // before anything is read: a book saved by an update that began earlier is then always found again (decision 13)
  const query = parseBooksQuery(new URL(request.url));
  if (!query.ok) return badRequest(query.message);
  if (env.STATS === undefined || env.DOWNLOADS === undefined) return statusOnly(503);
  try {
    const entries = await entriesFromTables(env.STATS);
    const shown = await listForReader(entries, query.value.schema, request.headers.get(CLIENT_HEADER), env.DOWNLOADS);
    const dates = await readDates(env.STATS, await datesSchemaOf(entries, query.value.schema, env.DOWNLOADS));
    return jsonAnswer(pageOf(shown, dates, query.value, asOf), request.method === "HEAD");
  } catch (error) {
    console.warn(`books api: the list was not answered (${error instanceof Error ? error.name : "error"})`);
    return statusOnly(503); // an empty or unreadable database is never an empty list
  }
}

/** The reader schema the dates are kept under: the request's own, or the newest one known (`latest`, or a schema newer than any known). */
async function datesSchemaOf(entries: readonly StoryEntry[], asked: SchemaRequest, bucket: R2Bucket): Promise<number> {
  const { newest } = await readersPlanFor(entries, bucket);
  return asked.kind === "schema" ? Math.min(asked.schema, newest) : newest;
}

// ---- the files ----

/** The address of the file on the story routes, or null when the schema's copy of the book has no such file. */
function targetOf(given: StoryEntry, segment: string, language: string, size: string, insideNumber: number): string | null {
  const base = `${STORIES_PREFIX}${given.id}/`;
  const version = `v=${given.version}`;
  if (segment === Segment.Cover) return given.hasCover ? `${base}cover?${version}` : null;
  if (insideNumber > 0) return given.heldInside?.includes(insideNumber) === true ? `${base}inside-${insideNumber}?${version}` : null;
  if (segment === Segment.Preview) return offersPreview(given) ? `${base}preview?${version}` : null;
  if (segment === Segment.Sound) return given.audio?.[language] === undefined ? null : `${base}audio/${language}?v=${given.audio[language]?.version}`;
  if (segment === Segment.PreviewSound) return offeredPreviewAudio(given, "")[language] === undefined ? null : `${base}preview-audio/${language}?v=${given.audio?.[language]?.version}`;
  if (size === "hd") return offersHd(given) ? `${base}download?${version}&size=hd` : null;
  if (size === "quick") return offersQuick(given) ? `${base}download?${version}&size=quick` : null;
  return `${base}download?${version}`;
}

/** `newest` when the address sent is the newest copy of that file, `older` when an older edition's file is sent (the server's own row, `api_requests`). */
function copyOf(newest: StoryEntry, given: StoryEntry, segment: string, language: string): "newest" | "older" {
  if (segment === Segment.Sound || segment === Segment.PreviewSound) return given.audio?.[language]?.version === newest.audio?.[language]?.version ? "newest" : "older";
  return given.version === newest.version ? "newest" : "older";
}

interface FileAsk {
  readonly id: string;
  readonly segment: string;
  readonly insideNumber: number;
  readonly language: string;
  readonly size: string;
  readonly schema: SchemaRequest;
}

function parseFileAsk(url: URL, pathname: string): Checked<FileAsk> | null {
  const [id = "", segment = "", ...extra] = pathname.slice(BOOKS_PREFIX.length).split("/");
  const inside = INSIDE_SEGMENT.exec(segment);
  if (!BOOK_ID.test(id) || extra.length > 0 || (!SEGMENTS.includes(segment) && inside === null)) return null; // no `/api/books/<id>` (decision 11), no other file
  const schema = parseSchema(url);
  if (!schema.ok) return schema;
  const language = url.searchParams.get("language") ?? "";
  if ((segment === Segment.Sound || segment === Segment.PreviewSound) && !isAudioLanguage(language)) return fail("language is needed: one known language code.");
  const size = url.searchParams.get("size") ?? "standard";
  if (!(SIZES as readonly string[]).includes(size) || (segment !== Segment.File && url.searchParams.has("size"))) return fail(`Unknown picture size. Use ${SIZES.join(" or ")}, and only on file.`);
  return { ok: true, value: { id, segment, insideNumber: inside === null ? 0 : Number(inside[1]), language, size, schema: schema.value } };
}

/**
 * The cover, the inside pictures and the preview may be replaced at the same version, and their story routes are kept up to an hour (`public, max-age=3600`). The address sent on therefore carries the
 * file's own marker (its etag, else its size), so a replaced file is another address and no cache gives the old bytes under the new date (review finding 1). No marker when it cannot be read.
 */
async function replaceableMarker(bucket: R2Bucket, given: StoryEntry, ask: FileAsk): Promise<string> {
  const key = ask.segment === Segment.Cover ? storyCoverKey(given.id) : ask.insideNumber > 0 ? `${storyFolder(given.id)}inside-${ask.insideNumber}.jpg` : ask.segment === Segment.Preview ? `${storyFolder(given.id)}preview-v${given.version}.dino` : null;
  if (key === null) return "";
  try {
    const head = await bucket.head(key);
    const marker = String(head?.etag ?? head?.size ?? "").replace(/[^0-9a-zA-Z]/g, "");
    return marker === "" ? "" : `&m=${marker}`;
  } catch {
    return ""; // no-fallback: without a marker the address is the versioned one, as before
  }
}

async function sendOn(request: Request, env: BooksEnv, pathPrefix: string, ask: FileAsk): Promise<Response> {
  if (env.DOWNLOADS === undefined) return statusOnly(503);
  let read: Awaited<ReturnType<typeof entryReadBy>>;
  try {
    read = await entryReadBy(env.DOWNLOADS, ask.id, ask.schema, request.headers.get(CLIENT_HEADER));
  } catch {
    return statusOnly(503); // a failed read of the folder is never a 404
  }
  if (read === null || read.given.needsNewerApp === true) return statusOnly(404);
  const bare = targetOf(read.given, ask.segment, ask.language, ask.size, ask.insideNumber);
  if (bare === null) return statusOnly(404);
  const target = `${bare}${await replaceableMarker(env.DOWNLOADS, read.given, ask)}`;
  return statusOnly(HTTP_TEMPORARY_REDIRECT, { Location: `${pathPrefix}${target}`, [COPY_HEADER]: copyOf(read.newest, read.given, ask.segment, ask.language) });
}

/** Answers `/api/books` and `/api/books/<id>/<file>` (GET and HEAD). `pathPrefix` is "" on the Dino host and "/dino" on workers.dev. */
export async function handleBooks(request: Request, env: BooksEnv, pathPrefix: string, clock: () => number = Date.now): Promise<Response> {
  if (request.method !== "GET" && request.method !== "HEAD") return statusOnly(405, { Allow: ALLOWED_METHODS });
  const url = new URL(request.url);
  if (url.pathname === BOOKS_API_PATH) return listBooks(request, env, clock);
  const ask = parseFileAsk(url, url.pathname);
  if (ask === null) return statusOnly(404);
  return ask.ok ? sendOn(request, env, pathPrefix, ask.value) : badRequest(ask.message);
}
