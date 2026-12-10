// Slice 570 item 3: copies every FREE book's current and one-behind files from the private store bucket into the public bucket `dino-free-files`.
//   node tools/dino/free-cdn/backfill.mjs            dry run (default): lists and compares, writes nothing
//   node tools/dino/free-cdn/backfill.mjs --apply    copies what is missing (needs the owner's go; never run by an agent unasked)
// Needs CLOUDFLARE_API_TOKEN (R2 edit) and CLOUDFLARE_ACCOUNT_ID. Same keys, same free rule and same file rule as the CI public copy
// (.github/scripts/publish-store-books.mjs: isPublicCopy, knownPublicKeys). A book is free when its meta.json says so by the shared accessOfMeta rule (absent, null or `free`) AND its content book.json
// (where one exists) does not disagree, re-checked just before its copies; anything else is paid and skipped. A failed object is counted and the run goes on.
// A second run copies nothing. Ends with one line: `copied N, skipped M, failed F, missing X, books K`; exit 1 when any object failed.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { isEntryPoint } from '../music/music-lib.mjs';
import { BUCKET_NAME } from '../../../.github/scripts/r2-wrangler.mjs';
import { FREE_BUCKET_NAME, accessOf, accessOfMeta, isPublicCopy, knownPublicKeys, knownStateOfMeta, nextCursorOf } from '../../../.github/scripts/publish-store-books.mjs';

export const STORY_PREFIX = 'dinoreader/stories/';
export const META_NAME = 'meta.json';
const API = 'https://api.cloudflare.com/client/v4';
const LIST_PAGE = 1000;
const DEFAULT_TYPE = 'application/octet-stream';

const CONTENT_ROOT = 'content/dino';
const BOOK_FILE = 'book.json';
const FREE = 'free';
const TRIES = 3;
const BACKOFF_MS = 500;
const HTTP_TOO_MANY = 429;
const HTTP_SERVER_ERROR = 500;

// The whole key is one path segment (%2F), as freeBucketApi.remove in publish-store-books.mjs does.
const objectUrl = (account, bucket, key) => `${API}/accounts/${account}/r2/buckets/${bucket}/objects/${encodeURIComponent(key)}`;
const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

/** Pure: whether a meta.json text is free by the shared rule (CI and the Worker's parseAccess): `access` absent, null or exactly `free`; any other value, or an unreadable text, is not free. */
export function isFreeMeta(metaText) {
  return accessOfMeta(metaText) === FREE;
}

/** The R2 REST API of one account: `list(bucket, prefix)` -> [{key, size, etag}], `get(bucket, key)` -> {bytes, contentType}, `put(bucket, key, bytes, contentType)`. A non-2xx answer throws; 429 and 5xx are tried 3 times with a short backoff. */
export function r2Rest(token, account, fetchFn = fetch, sleep = wait) {
  const auth = { Authorization: `Bearer ${token}` };
  const fail = (what, response) => new Error(`${what} answered ${response.status}`);
  const send = async (url, init) => {
    for (let attempt = 1; ; attempt++) {
      const response = await fetchFn(url, init);
      if (attempt >= TRIES || (response.status !== HTTP_TOO_MANY && response.status < HTTP_SERVER_ERROR)) return response;
      await sleep(BACKOFF_MS * attempt);
    }
  };
  return {
    async list(bucket, prefix) {
      const found = [];
      let cursor = null;
      do {
        const query = `prefix=${encodeURIComponent(prefix)}&per_page=${LIST_PAGE}${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ''}`;
        const response = await send(`${API}/accounts/${account}/r2/buckets/${bucket}/objects?${query}`, { headers: auth });
        if (!response.ok) throw fail(`listing ${bucket}`, response);
        const body = await response.json();
        found.push(...(body.result ?? []).map(({ key, size, etag }) => ({ key, size, etag })));
        cursor = nextCursorOf(body);
      } while (cursor !== null);
      return found;
    },
    async get(bucket, key) {
      const response = await send(objectUrl(account, bucket, key), { headers: auth });
      if (!response.ok) throw fail(`reading ${bucket}/${key}`, response);
      return { bytes: new Uint8Array(await response.arrayBuffer()), contentType: response.headers.get('content-type') ?? DEFAULT_TYPE };
    },
    async put(bucket, key, bytes, contentType) {
      const response = await send(objectUrl(account, bucket, key), { method: 'PUT', headers: { ...auth, 'Content-Type': contentType }, body: bytes });
      if (!response.ok) throw fail(`writing ${bucket}/${key}`, response);
    },
  };
}

/** Pure: the keys the public bucket should hold for one meta.json text: cover, the current and one-behind packages, and each listed audio pack at its version and the one behind. */
export function wantedKeys(id, metaText) {
  const state = knownStateOfMeta(metaText);
  const behind = Object.entries(state.audio ?? {}).map(([language, record]) => [language, Number(record?.version) - 1]).filter(([, version]) => Number.isInteger(version) && version > 0);
  const extra = behind.map(([language, version]) => `${STORY_PREFIX}${id}/audio-${language}-v${version}.zip`);
  return [...new Set([...knownPublicKeys(id, state), ...extra])].filter((key) => isPublicCopy({ name: key.split('/').pop() }));
}

/** Pure: whether the public object already is the private one: the same size, and the same etag unless either is a multipart etag (contains "-", which depends on part size). */
export function sameObject(source, target) {
  if (!target || source.size !== target.size) return false;
  return source.etag === target.etag || String(source.etag).includes('-') || String(target.etag).includes('-');
}

/** The meta.json text of a book when it is free (meta.json free by accessOfMeta AND its content book.json says `free` by CI's accessOf rule); null when paid, disagreeing, or with no book.json entry (counted in `stats.unlisted`). */
async function freeMetaText(rest, id, contentAccess, say, stats = { unlisted: 0 }) {
  const text = new TextDecoder().decode((await rest.get(BUCKET_NAME, `${STORY_PREFIX}${id}/${META_NAME}`)).bytes);
  const content = contentAccess.get(id);
  if (content === undefined) {
    stats.unlisted++;
    say(`skipping ${id}: no content book.json has this story id, so its access cannot be confirmed`);
    return null;
  }
  if (isFreeMeta(text) && content === FREE) return text;
  say(`skipping ${id}: not free (meta.json ${isFreeMeta(text) ? 'says free' : 'is not exactly "free"'}, book.json ${content})`);
  return null;
}

/** The free books of the private bucket as `{ id, text }`; a book whose meta.json cannot be read is counted in `failed`. */
async function freeBooks(rest, listing, contentAccess, say) {
  const books = [];
  const stats = { unlisted: 0 };
  let failed = 0;
  for (const { key } of listing.filter((object) => object.key.endsWith(`/${META_NAME}`))) {
    const id = /^dinoreader\/stories\/([0-9a-f]{32})\/meta\.json$/.exec(key)?.[1];
    if (!id) continue;
    try {
      const text = await freeMetaText(rest, id, contentAccess, say, stats);
      if (text !== null) books.push({ id, text });
    } catch (error) {
      failed++;
      say(`failed reading ${key}: ${error.message}`);
    }
  }
  return { books, failed, unlisted: stats.unlisted };
}

/** Copies one key when the public bucket lacks it; returns `copied`, `skipped` or `missing` (nothing in the private bucket to copy). Throws when the read, the size check or the write fails. */
async function copyOne(rest, key, privateByKey, publicByKey, apply, say) {
  const source = privateByKey.get(key);
  if (!source) return 'missing';
  if (sameObject(source, publicByKey.get(key))) return 'skipped';
  say(`${apply ? 'copying' : 'would copy'} ${key} (${source.size} bytes)`);
  if (apply) {
    const { bytes, contentType } = await rest.get(BUCKET_NAME, key);
    if (bytes.length !== source.size) throw new Error(`${key} read ${bytes.length} bytes, listing said ${source.size}`);
    await rest.put(FREE_BUCKET_NAME, key, bytes, contentType);
  }
  return 'copied';
}

/** Copies one book's wanted keys; one failing key is counted and the rest go on. The book's access is read again first: a book that turned paid is left alone. */
async function copyBook(book, context, counts) {
  const { rest, contentAccess, say, privateByKey, publicByKey, apply } = context;
  let text;
  try {
    text = await freeMetaText(rest, book.id, contentAccess, say);
  } catch (error) {
    counts.failed++;
    say(`failed re-reading the access of ${book.id}: ${error.message}`);
    return;
  }
  if (text === null) return;
  for (const key of wantedKeys(book.id, text)) {
    try {
      counts[await copyOne(rest, key, privateByKey, publicByKey, apply, say)]++;
    } catch (error) {
      counts.failed++;
      say(`failed ${key}: ${error.message}`);
    }
  }
}

/** Runs the backfill; returns `{ copied, skipped, failed, missing, books, line }`. With `apply` false it only counts what it would copy (`copied` then means "would copy"). `contentAccess` maps a story id to its book.json access. */
export async function runBackfill({ rest, apply = false, say = () => {}, contentAccess = new Map() }) {
  say(apply ? 'mode: apply' : 'mode: dry run (nothing is written; pass --apply to copy)');
  const privateList = await rest.list(BUCKET_NAME, STORY_PREFIX);
  const publicList = await rest.list(FREE_BUCKET_NAME, STORY_PREFIX);
  const privateByKey = new Map(privateList.map((object) => [object.key, object]));
  const publicByKey = new Map(publicList.map((object) => [object.key, object]));
  const { books, failed, unlisted } = await freeBooks(rest, privateList, contentAccess, say);
  const counts = { copied: 0, skipped: unlisted, missing: 0, failed };
  for (const book of books) await copyBook(book, { rest, contentAccess, say, privateByKey, publicByKey, apply }, counts);
  const line = `copied ${counts.copied}, skipped ${counts.skipped}, failed ${counts.failed}, missing ${counts.missing}, books ${books.length}`;
  say(line);
  return { ...counts, books: books.length, line };
}

function parseBook(text) {
  try {
    const info = JSON.parse(text);
    return info !== null && typeof info === 'object' && !Array.isArray(info) ? info : null;
  } catch {
    return null;
  }
}

/** Story id (lower case) -> `free` or `paid` from each content folder's book.json, by CI's own accessOf rule (only an explicit `free` is free; no `access` is paid). With duplicate ids, paid wins. A malformed or id-less book.json is skipped with a printed reason and counted: returns `{ access, skipped }`. */
export function readContentAccess(root = CONTENT_ROOT, say = () => {}) {
  const access = new Map();
  let skipped = 0;
  for (const entry of readdirSync(root, { withFileTypes: true })) {
    const path = join(root, entry.name, BOOK_FILE);
    if (!entry.isDirectory() || !existsSync(path)) continue;
    const info = parseBook(readFileSync(path, 'utf8'));
    const id = info?.id;
    if (id === undefined || id === null || id === '') {
      skipped++;
      say(`skipping ${path}: ${info === null ? 'malformed book.json' : 'book.json has no id'}`);
      continue;
    }
    const key = String(id).toLowerCase();
    const state = accessOf(info, entry.name).access;
    access.set(key, access.get(key) === 'paid' ? 'paid' : state);
  }
  return { access, skipped };
}

async function main(argv) {
  const token = process.env.CLOUDFLARE_API_TOKEN;
  const account = process.env.CLOUDFLARE_ACCOUNT_ID;
  if (!token || !account) throw new Error('set CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID');
  const say = (line) => console.log(line);
  const { access, skipped } = readContentAccess(CONTENT_ROOT, say);
  if (skipped > 0) say(`${skipped} book.json file(s) skipped (malformed or no id)`);
  const result = await runBackfill({ rest: r2Rest(token, account), apply: argv.includes('--apply'), say, contentAccess: access });
  if (result.failed > 0) process.exitCode = 1;
}

if (isEntryPoint(import.meta.url)) {
  main(process.argv.slice(2)).catch((error) => {
    console.error(error.message);
    process.exit(1);
  });
}
