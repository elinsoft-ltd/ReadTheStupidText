// Slice 786 part A: the book update. It reads the bucket the way the list does, compares each book with what the tables hold (source_hash)
// and writes the changed books in one D1 batch (one transaction). It runs every hour beside the rollup and on `POST /api/stories/sync`
// (the publish job calls it after an upload). It writes nothing when a read fails, when it finds no book, or when more than half of the
// listed books are gone; each of those logs one line. The list reads the tables (part B); this update still reads the BUCKET, never the tables.

import { bookRowsOf, sourceHashOf, updateStatements } from "./book-tables.ts";
import type { BookWrite, KnownLists } from "./book-tables.ts";
import { editionBody } from "./book-editions.ts";
import { deriveDates } from "./book-dates.ts";
import { reconcileChanges } from "./book-changes.ts";
import { readEntries, writeKeptList, writeKeptListIfMissing } from "./stories.ts";
import type { StoryEntry } from "./stories.ts";
import { SyncResultName, SyncTrigger, postSyncRow } from "./api-timing.ts";
import type { SyncResultKind, SyncRow, SyncTriggerName } from "./api-timing.ts";
import { ninjalogToken } from "./ninjalog.ts";
import type { NinjalogEnv, NinjalogFetch } from "./ninjalog.ts";

export const BOOK_SYNC_PATH = "/api/stories/sync";
export const SYNC_KEY_HEADER = "X-Book-Sync-Key";
export const META_LAST_RUN = "book_sync_last_run";
export const META_LAST_RESULT = "book_sync_last_result";
const GONE_LIMIT = 0.5;
const HTTP_UNAUTHORIZED = 401;
const HTTP_METHOD_NOT_ALLOWED = 405;
const HTTP_FAILED = 500;

export const SyncOutcome = { Done: "done", Failed: "failed", NoBooks: "no-books", TooManyGone: "too-many-gone", NoBinding: "no-binding" } as const;
export type SyncOutcomeName = (typeof SyncOutcome)[keyof typeof SyncOutcome];

export interface SyncResult {
  readonly outcome: SyncOutcomeName;
  readonly changed: number;
  readonly gone: number;
}

export interface BookSyncEnv {
  readonly DOWNLOADS?: R2Bucket;
  readonly STATS?: D1Database;
  /** The key the publish job sends (a Worker secret, `BOOK_SYNC_TOKEN`); without it the sync route refuses every call. */
  readonly BOOK_SYNC_TOKEN?: string;
}

interface StoredBook {
  readonly book_id: string;
  readonly source_hash: string;
  readonly is_listed: number;
}

function errorName(error: unknown): string {
  return error instanceof Error ? error.name : "error";
}

function result(outcome: SyncOutcomeName, changed = 0, gone = 0): SyncResult {
  return { outcome, changed, gone };
}

async function knownLists(db: D1Database): Promise<KnownLists> {
  const [languages, themes] = await db.batch<Record<string, string>>([db.prepare("SELECT language_code AS code FROM languages"), db.prepare("SELECT theme_code AS code FROM themes")]);
  return { languages: new Set((languages?.results ?? []).map((row) => row["code"] as string)), themes: new Set((themes?.results ?? []).map((row) => row["code"] as string)) };
}

async function storedBooks(db: D1Database): Promise<Map<string, StoredBook>> {
  const { results } = await db.prepare("SELECT book_id, source_hash, is_listed FROM books").all<StoredBook>();
  return new Map(results.map((row) => [row.book_id, row]));
}

/** The books whose rows differ from the tables (new, changed, or listed again after being gone). */
async function changedBooks(entries: readonly StoryEntry[], known: KnownLists, stored: ReadonlyMap<string, StoredBook>): Promise<BookWrite[]> {
  const changed: BookWrite[] = [];
  for (const entry of entries) {
    const rows = bookRowsOf(entry, known);
    if (rows === null) continue;
    const hash = await sourceHashOf(rows);
    const held = stored.get(entry.id);
    if (held === undefined || held.source_hash !== hash || held.is_listed !== 1) changed.push({ rows, hash });
  }
  return changed;
}

/** Listed books the bucket no longer holds. A book whose folder is there but unreadable is not gone: it stays listed as it is. */
function goneIds(entries: readonly StoryEntry[], stored: ReadonlyMap<string, StoredBook>, unreadable: readonly string[]): string[] {
  const seen = new Set([...entries.map((entry) => entry.id), ...unreadable]);
  return [...stored.values()].filter((book) => book.is_listed === 1 && !seen.has(book.book_id)).map((book) => book.book_id);
}

async function writeMeta(db: D1Database, at: string, outcome: SyncOutcomeName): Promise<void> {
  const sql = "INSERT INTO meta (key, value) VALUES (?, ?) ON CONFLICT (key) DO UPDATE SET value = excluded.value";
  try {
    await db.batch([db.prepare(sql).bind(META_LAST_RUN, at), db.prepare(sql).bind(META_LAST_RESULT, outcome)]);
  } catch (error) {
    console.warn(`book sync: the run note was not saved (${errorName(error)})`);
  }
}

/** What one bucket read found: the readable books, and the ids of folders it could not read (kept listed, named in one log line). */
interface BucketRead {
  readonly entries: readonly StoryEntry[];
  readonly unreadable: readonly string[];
}

async function apply(db: D1Database, bucket: R2Bucket, read: BucketRead, stamp: string): Promise<SyncResult> {
  const { entries, unreadable } = read;
  if (unreadable.length > 0) console.warn(`book sync: kept as they are, their meta.json or package could not be read: ${unreadable.join(" ")}`);
  const known = await knownLists(db);
  const stored = await storedBooks(db);
  const gone = goneIds(entries, stored, unreadable);
  const listed = [...stored.values()].filter((book) => book.is_listed === 1).length;
  if (listed > 0 && gone.length > listed * GONE_LIMIT) {
    console.warn(`book sync: nothing written, ${gone.length} of ${listed} listed books are gone from the bucket`);
    return result(SyncOutcome.TooManyGone, 0, gone.length);
  }
  const changed = await changedBooks(entries, known, stored);
  const seenIds = [...entries.map((entry) => entry.id), ...unreadable];
  if (changed.length > 0 || gone.length > 0) await db.batch(updateStatements(db, stamp, changed, seenIds));
  const editions = await syncEditions(db, entries);
  await reconcileChanges(db); // Slice 789 B2: a book written (or removed) by this run, and a book that predates the date tables, is dated from books.updated_at
  const files = await deriveDates(db, bucket, entries, stamp); // Slice 789 B2: the dates of the files, per reader schema (after the editions: they decide which copy a schema gets)
  console.log(`book sync: ${changed.length} books written, ${gone.length} no longer listed, ${editions} editions written, ${files} file dates written`);
  return result(SyncOutcome.Done, changed.length + editions, gone.length);
}

const EDITION_SQL = `INSERT INTO book_editions (book_id, edition_id, body)
  SELECT json_extract(j.value, '$.b'), json_extract(j.value, '$.e'), json_extract(j.value, '$.body') FROM json_each(?1) j
  JOIN books b ON b.book_id = json_extract(j.value, '$.b')
  WHERE true ON CONFLICT (book_id, edition_id) DO UPDATE SET body = excluded.body`;

/**
 * Slice 806 A3: stores the good editions the bucket read found (new ones, or a changed body), never deleting one. Separate from the books' own write and never throws: a database
 * without the table, or a refused write, is one log line and the books stay exactly as they are. Returns how many rows it wrote.
 */
async function syncEditions(db: D1Database, entries: readonly StoryEntry[]): Promise<number> {
  try {
    const rows = entries.flatMap((entry) => (entry.editions ?? []).map((edition) => ({ b: entry.id, e: edition.id, body: editionBody(edition) })));
    if (rows.length === 0) return 0;
    const { results } = await db.prepare("SELECT book_id AS b, edition_id AS e, body FROM book_editions").all<{ b: string; e: string; body: string }>();
    const stored = new Map(results.map((row) => [`${row.b}/${row.e}`, row.body]));
    const changed = rows.filter((row) => stored.get(`${row.b}/${row.e}`) !== row.body);
    if (changed.length === 0) return 0;
    await db.batch([db.prepare(EDITION_SQL).bind(JSON.stringify(changed))]);
    return changed.length;
  } catch (error) {
    console.warn(`book sync: editions not written, the books are as they were (${errorName(error)})`);
    return 0;
  }
}

async function readBucket(bucket: R2Bucket): Promise<BucketRead | null> {
  try {
    const unreadable: string[] = [];
    const skipped: string[] = [];
    const entries = await readEntries(bucket, true, unreadable, true, skipped);
    if (skipped.length > 0) console.warn(`book sync: ${skipped.length} edition file(s) not used (broken, or naming a file the folder does not hold)`);
    return { entries, unreadable };
  } catch (error) {
    console.warn(`book sync: nothing written, the bucket could not be read (${errorName(error)})`);
    return null;
  }
}

/** One update. `stamp` is taken BEFORE the bucket is read, so a read that started earlier never overwrites a later one. Never throws. */
export async function runBookSync(env: BookSyncEnv, now: () => Date = () => new Date()): Promise<SyncResult> {
  if (env.DOWNLOADS === undefined || env.STATS === undefined) {
    console.warn("book sync: skipped, no DOWNLOADS or STATS binding");
    return result(SyncOutcome.NoBinding);
  }
  const stamp = now().toISOString();
  const read = await readBucket(env.DOWNLOADS);
  let outcome: SyncResult = result(SyncOutcome.Failed);
  if (read !== null && read.entries.length === 0) {
    console.warn("book sync: nothing written, the bucket holds no book");
    outcome = result(SyncOutcome.NoBooks);
  } else if (read !== null) {
    outcome = await apply(env.STATS, env.DOWNLOADS, read, stamp).catch((error: unknown) => {
      console.warn(`book sync: nothing written, the database refused the update (${errorName(error)})`);
      return result(SyncOutcome.Failed);
    });
  }
  if (outcome.outcome === SyncOutcome.Done) await keepList(env.DOWNLOADS, env.STATS, outcome);
  await writeMeta(env.STATS, stamp, outcome.outcome);
  return outcome;
}

/** Slice 786 C4: the Ninjalog `result` word of one run. A run that wrote nothing because it refused to (no book, too many gone) is `refused`. */
export function syncResultOf(outcome: SyncResult): SyncResultKind {
  if (outcome.outcome === SyncOutcome.Done) return outcome.changed > 0 || outcome.gone > 0 ? SyncResultName.Ok : SyncResultName.Unchanged;
  return outcome.outcome === SyncOutcome.NoBooks || outcome.outcome === SyncOutcome.TooManyGone ? SyncResultName.Refused : SyncResultName.Failed;
}

/** The books listed after the run, read once from the tables; undefined when they cannot be read (a run that stopped early, no binding). Never throws. */
async function listedCount(db: D1Database | undefined): Promise<number | undefined> {
  if (db === undefined) return undefined;
  try {
    const row = await db.prepare("SELECT COUNT(*) AS n FROM books WHERE is_listed = 1").first<{ n: number }>();
    return row?.n;
  } catch {
    // no-fallback: the count is an extra on the row; without it the row goes out with no `listed`
    return undefined;
  }
}

async function rowAfter(env: BookSyncEnv & NinjalogEnv, trigger: SyncTriggerName, outcome: SyncResult, ms: number): Promise<SyncRow> {
  const listed = ninjalogToken(env) === null ? undefined : await listedCount(env.STATS);
  return { trigger, result: syncResultOf(outcome), changed: outcome.changed, listed, ms };
}

/**
 * One update plus its `book_sync` row (never throws, never changes the result). With `defer` (the publish call) the row is posted after the answer;
 * without it (the hourly cron, already inside `waitUntil`) the post is awaited here.
 */
export async function timedBookSync(
  env: BookSyncEnv & NinjalogEnv,
  trigger: SyncTriggerName,
  defer?: (work: Promise<unknown>) => void,
  send?: NinjalogFetch,
  clock: () => number = Date.now,
): Promise<SyncResult> {
  const started = clock();
  const outcome = await runBookSync(env);
  const ms = clock() - started;
  const posting = rowAfter(env, trigger, outcome, ms).then((row) => postSyncRow(env, row, send)).catch(() => false);
  if (defer === undefined) await posting;
  else defer(posting);
  return outcome;
}

/** Slice 786 B3: after an update that changed something, and when the kept file is missing, the finished list is written again as one file in the bucket. */
async function keepList(bucket: R2Bucket, db: D1Database, outcome: SyncResult): Promise<void> {
  if (outcome.changed > 0 || outcome.gone > 0) await writeKeptList(bucket, db);
  else await writeKeptListIfMissing(bucket, db);
}

async function digestOf(text: string): Promise<Uint8Array> {
  return new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(text)));
}

/** Constant-time check of the key; false when the Worker has no secret or the call has no key. The key is never logged. */
export async function keyMatches(given: string | null, secret: string | undefined): Promise<boolean> {
  if (secret === undefined || secret === "" || given === null) return false;
  const [a, b] = await Promise.all([digestOf(given), digestOf(secret)]);
  let difference = 0;
  for (let index = 0; index < a.length; index += 1) difference |= (a[index] as number) ^ (b[index] as number);
  return difference === 0;
}

/** `POST /api/stories/sync`: the publish job's call. 401 without the right key (also when the Worker has none), 200 with the result, 500 when the update failed. */
export async function handleBookSync(request: Request, env: BookSyncEnv & NinjalogEnv, defer?: (work: Promise<unknown>) => void): Promise<Response> {
  if (request.method !== "POST") return new Response(null, { status: HTTP_METHOD_NOT_ALLOWED, headers: { Allow: "POST" } });
  if (!(await keyMatches(request.headers.get(SYNC_KEY_HEADER), env.BOOK_SYNC_TOKEN))) return new Response(null, { status: HTTP_UNAUTHORIZED });
  const outcome = await timedBookSync(env, SyncTrigger.Publish, defer);
  const failed = outcome.outcome !== SyncOutcome.Done;
  return new Response(JSON.stringify(outcome), { status: failed ? HTTP_FAILED : 200, headers: { "Content-Type": "application/json", "Cache-Control": "no-store" } });
}
