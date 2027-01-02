#!/usr/bin/env node
// Slice 801 part C: a publish (and a pull request that changes books or the reader schema) must never hide a sound language from a reader that the live
// `app-config` still allows (2026-12-31: `de`, `fr`, `it`, `pl`, `pt` were listed with no older reader, so every app of reader 2 got no sound for them).
//
// Inputs: the reader verdict of `BookBuilder check-schema --verdict`, the live store list, the live `app-config` (read fresh, fail closed), the tracked exceptions
// (tools/dino/reader-schema/hidden-packs.json, each with a reason), ReaderSchema.Version from source, the store books of content/dino and the `dino-v*` git tags.
// What the guard calls "the new listing" is what the publisher writes: `withReaders({ 'Schema-version': current }, judged.readers)`.
//
// Usage: node .github/scripts/check-hidden-packs.mjs --reader-verdict <file> [--live-file <file>] [--config-file <file>] [--exceptions <file>] [--source <ReaderSchema.cs>]
//        --read-back [--live-file <api json>]   Slice 804 B2, read-only: every paid book of the live list has a preview and a preview sound for each language it has sound in; exit 1 names the rest.
//        --print-allowed [--config-file <file>] [--source <ReaderSchema.cs>]   Slice 806 A2, read-only: prints the older readers the live minimums still allow, as `1,2,3` (an empty line: none).
//        [--held-file <json>]   Slice 806 A6: the private bucket's folder listing (`{ id: [{ name, size }] }`); with it, or with CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID in the environment, a book that HAS
//        edition files counts a language only when an allowed reader reads it in its own edition. No edition, or an unreadable bucket or edition file: as strict as before.
//        ... --meta <built meta.json> --id <story id>   one book (the hand upload, Slice 801 C7): writes the verdict's older readers into that file, then checks the file that will be sent.
import { execFileSync, spawnSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { canRead, chooseEdition, readEditions } from '../../worker/book-editions.ts';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { heldFromJson, listHeldFromBucket, STORIES_PREFIX, workerHeldOf } from './older-editions.mjs';
import { BUCKET_NAME, wranglerCommand } from './r2-wrangler.mjs';
import { SCHEMA_FILE, supports, versionIn } from './check-schema-packs.mjs';
import { APP_CONFIG_URL, STORE_API_URL, liveFromApi, readContentBooks, readerVerdictFrom, withReaders, withVerdictReaders } from './publish-store-books.mjs';

export const EXCEPTIONS_FILE = 'tools/dino/reader-schema/hidden-packs.json';
export const PLATFORMS = [
  { key: 'android', name: 'Android' },
  { key: 'ios', name: 'iOS' },
  { key: 'windows', name: 'Windows' },
];
const TAG_PATTERN = /^dino-v(\d+)\.(\d+)\.(\d+)$/;
const VERSION_PATTERN = /^(\d+)\.(\d+)\.(\d+)$/;
const SCHEMA_FIELD = 'Schema-version';
const FIRST_READER = 1;
const FETCH_TRIES = 3;
const FETCH_TIMEOUT_MS = 30_000;
const RETRY_WAIT_MS = 5_000;
const READ_BACK_TRIES = 6;
const READ_BACK_WAIT_MS = 60_000;
const TAIL = 'Rebuild the pack so it is listed for that reader, raise the app minimum in app-config, or add it to tools/dino/reader-schema/hidden-packs.json with a reason, on purpose.';

const partsOf = (text) => {
  const found = VERSION_PATTERN.exec(String(text));
  return found ? [Number(found[1]), Number(found[2]), Number(found[3])] : null;
};
const compare = (a, b) => a[0] - b[0] || a[1] - b[1] || a[2] - b[2];
const textOf = (parts) => parts.join('.');

// ---- tags: which reader each app version is ----

function readerAt(tag, source) {
  if (source === null) return FIRST_READER;
  const version = versionIn(source);
  if (version === null) throw new Error(`${SCHEMA_FILE} at ${tag} exists but holds no readable version, so the reader of that app is unknown and the publish stops.`);
  return version;
}

/** Pure: `[{ version: [a,b,c], reader }]` oldest first, from the `dino-v*` tag names; `readSchema(tag)` gives ReaderSchema.cs at the tag, or null when the tag really has no such file (reader 1). A file with no readable version throws. */
export function readersByTag(tags, readSchema) {
  const table = tags.map((tag) => ({ tag, match: TAG_PATTERN.exec(tag) })).filter(({ match }) => match)
    .map(({ tag, match }) => ({ version: [Number(match[1]), Number(match[2]), Number(match[3])], reader: readerAt(tag, readSchema(tag)) }));
  if (table.length === 0) throw new Error('No dino-v<x.y.z> git tag was found, so the apps the minimum versions allow cannot be mapped to readers (a shallow clone has no tags: fetch them).');
  return table.sort((a, b) => compare(a.version, b.version));
}

export function gitTags() {
  return execFileSync('git', ['tag', '--list', 'dino-v*'], { encoding: 'utf8' }).split('\n').map((line) => line.trim()).filter(Boolean);
}

/** ReaderSchema.cs at a tag; null only when `git ls-tree` says the tag holds no such file (reader 1). Any failing git command throws and the publish stops. `run` is git's runner (injectable for tests). */
export function schemaAtTag(tag, run = execFileSync) {
  const git = (...args) => run('git', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
  try {
    if (String(git('ls-tree', '--full-tree', '--name-only', tag, '--', SCHEMA_FILE)).trim() === '') return null;
    return String(git('show', `${tag}:${SCHEMA_FILE}`));
  } catch (error) {
    throw new Error(`Reading ${SCHEMA_FILE} at tag ${tag} failed (${error instanceof Error ? error.message : String(error)}), so the reader of that app is unknown and the publish stops.`);
  }
}

// ---- app-config ----

/** Pure: `{ android, ios, windows }` minimum versions (as parts) from the /api/app-config body. Throws on anything not readable: a guess could let a hidden language through. */
export function minimumsFromConfig(body) {
  if (body === null || typeof body !== 'object' || Array.isArray(body)) throw new Error('The live app-config is not a JSON object, so the allowed app versions are unknown.');
  return Object.fromEntries(PLATFORMS.map(({ key }) => {
    const parts = partsOf(body[key]?.minVersion);
    if (!parts) throw new Error(`The live app-config has no readable minVersion for ${key}, so the allowed app versions are unknown.`);
    return [key, parts];
  }));
}

/**
 * Pure: the readers an app can still have, oldest first: `[{ reader, from, to, platforms }]`. A reader is allowed on a platform when a tag of that reader is at or above that platform's minimum;
 * `from` is clipped to the lowest minimum. The current reader is always in the list (its apps are the ones about to be published for).
 */
export function allowedReaders(table, minimums, current) {
  const found = new Map();
  for (const { key, name } of PLATFORMS) {
    for (const { version, reader } of table.filter((row) => compare(row.version, minimums[key]) >= 0)) {
      const entry = found.get(reader) ?? { reader, platforms: [], tags: [] };
      if (!entry.platforms.includes(name)) entry.platforms.push(name);
      entry.tags.push(version);
      found.set(reader, entry);
    }
  }
  const lowest = Object.values(minimums).sort(compare)[0];
  const entry = found.get(current) ?? { reader: current, platforms: PLATFORMS.map(({ name }) => name), tags: [] };
  found.set(current, entry);
  return [...found.values()].filter((one) => one.reader <= current).sort((a, b) => a.reader - b.reader).map(({ reader, platforms, tags }) => {
    const ordered = tags.sort(compare);
    const from = ordered.length === 0 ? null : (compare(ordered[0], lowest) < 0 ? lowest : ordered[0]);
    return { reader, platforms, from: from && textOf(from), to: ordered.length === 0 ? null : textOf(ordered[ordered.length - 1]) };
  });
}

function versionsText({ from, to }) {
  if (!from) return 'the newest app';
  return from === to ? `app ${from}` : `apps ${from} to ${to}`;
}

// ---- exceptions ----

const exceptionKey = (reader, language, stem) => `${reader}/${language}/${stem}`;

/** Pure: the tracked exceptions as a Set of `<reader>/<language>/<stem>`. An exception with no reason, reader, language or book list is an error. */
export function exceptionsFrom(text) {
  const list = JSON.parse(text)?.exceptions;
  if (!Array.isArray(list)) throw new Error('hidden-packs.json has no "exceptions" list.');
  const keys = new Set();
  list.forEach((entry, index) => {
    const label = `exception ${index + 1} of hidden-packs.json`;
    if (typeof entry?.reason !== 'string' || entry.reason.trim() === '') throw new Error(`${label} has no reason: a hidden language is added there on purpose, with the reason why.`);
    if (!Number.isInteger(entry.reader) || typeof entry.language !== 'string' || !Array.isArray(entry.books)) throw new Error(`${label} needs a reader number, a language and a list of books.`);
    entry.books.forEach((stem) => keys.add(exceptionKey(entry.reader, entry.language, stem)));
  });
  return keys;
}

// ---- the check ----

const languageName = (code) => {
  try {
    return new Intl.DisplayNames(['en'], { type: 'language' }).of(code) ?? code;
  } catch {
    return code; // no-fallback: a name is only wording
  }
};

function line({ stem, language, allowed, what }) {
  const platforms = allowed.platforms.join(', ');
  return `${stem}: ${languageName(language)} (${language}) ${what} reader ${allowed.reader} (${versionsText(allowed)}), which the app minimum still allows on ${platforms}. ${TAIL}`;
}

/** Pure: every verdict pack of a store book that the new listing would not offer to an allowed reader (and is not excepted). */
function notListed({ verdict, stems, allowed, excepted, current, counts = STRICT }) {
  return [...verdict.values()].filter((pack) => stems.has(pack.stem)).flatMap((pack) => {
    const listing = withReaders({ [SCHEMA_FIELD]: current }, pack.readers);
    return allowed.filter((one) => !supports(listing, one.reader) && !excepted.has(exceptionKey(one.reader, pack.language, pack.stem)) && counts(pack.id, one.reader, pack.language))
      .map((one) => line({ stem: pack.stem, language: pack.language, allowed: one, what: 'would not be listed for' }));
  });
}

/** Pure: every language the live list offers an allowed reader for a book still in content that the verdict no longer holds at all (and is not excepted). */
function dropped({ verdict, books, live, allowed, excepted, counts = STRICT }) {
  const held = new Set([...verdict.values()].map((pack) => `${String(pack.id).toLowerCase()}/${pack.language}`));
  const liveById = new Map(live.map((story) => [String(story.id).toLowerCase(), story]));
  return books.flatMap(({ stem, id }) => Object.entries(liveById.get(String(id).toLowerCase())?.audio ?? {})
    .filter(([language]) => !held.has(`${String(id).toLowerCase()}/${language}`))
    .flatMap(([language, info]) => allowed.filter((one) => supports(info, one.reader) && !excepted.has(exceptionKey(one.reader, language, stem)) && counts(id, one.reader, language))
      .map((one) => line({ stem, language, allowed: one, what: 'is live for, and the reader verdict no longer holds it, so it would be dropped for' }))));
}

/** Pure: the lines of every language a publish would hide from an allowed reader; an empty array means the publish may go on. */
export function hiddenProblems({ verdict, live, books, minimums, table, exceptions, current, counts = STRICT }) {
  const allowed = allowedReaders(table, minimums, current);
  const stems = new Set(books.map((book) => book.stem));
  const context = { verdict, stems, books, live, allowed, excepted: exceptions, current, counts };
  return [...notListed(context), ...dropped(context)];
}

/** Pure: the languages of the built meta.json (the file that will be sent) an allowed reader would not be offered, and the languages the live list offers that the file no longer holds. */
export function metaProblems({ meta, stem, live, allowed, excepted, counts = STRICT }) {
  const audio = meta?.audio ?? {};
  const free = (language, keep) => allowed.filter((one) => keep(one) && !excepted.has(exceptionKey(one.reader, language, stem)) && counts(meta?.id, one.reader, language));
  const kept = Object.entries(audio).flatMap(([language, info]) => free(language, (one) => !supports(info, one.reader))
    .map((one) => line({ stem, language, allowed: one, what: 'would not be listed in the meta.json to be sent for' })));
  const liveStory = live.find((story) => String(story.id).toLowerCase() === String(meta?.id ?? '').toLowerCase());
  const gone = Object.entries(liveStory?.audio ?? {}).filter(([language]) => !(language in audio))
    .flatMap(([language, info]) => free(language, (one) => supports(info, one.reader))
      .map((one) => line({ stem, language, allowed: one, what: 'is live for, and the meta.json to be sent no longer holds it, so it would be dropped for' })));
  return [...kept, ...gone];
}

/** The one-book check of a built meta.json: writes the verdict's older readers into the file (as the publisher does), then judges it. */
function checkMetaFile({ metaPath, id, verdict, live, books, minimums, table, exceptions, current, counts }) {
  if (!/^[0-9a-f]{32}$/.test(id)) throw new Error('--meta needs --id <story id> (32 hex characters).');
  const book = books.find((one) => String(one.id).toLowerCase() === id);
  if (!book) throw new Error(`No content/dino book has the id ${id}, so its meta.json cannot be checked.`);
  const text = withVerdictReaders(readFileSync(metaPath, 'utf8'), id, verdict);
  writeFileSync(metaPath, text);
  return metaProblems({ meta: { ...JSON.parse(text), id }, stem: book.stem, live, allowed: allowedReaders(table, minimums, current), excepted: exceptions, counts });
}

// ---- Slice 806 A6: a book that HAS an edition keeps each allowed schema's language from that edition ----

/** The rule before editions: every problem counts. It is the default, and what a book with no edition (or whose editions cannot all be read) gets. */
const STRICT = () => true;

/**
 * Pure: which problem lines still count, given `editions` = `{ <book id>: Edition[] }` for the books whose edition files were ALL read. A book not in it (no edition, or any edition file or the bucket
 * unreadable) is strict. For a book in it the schema keeps what its own edition (decision 9's choice) holds, so a language counts only when that edition reads it for that schema: a language
 * the schema never read in its own edition cannot be lost.
 */
export function countsWith(editions) {
  return (id, reader, language) => {
    const books = editions[String(id ?? '').toLowerCase()];
    if (books === undefined || books.length === 0) return true;
    const own = chooseEdition(books, [reader]);
    return own !== null && own.audio[language] !== undefined && canRead(own.audio[language], reader);
  };
}

/**
 * The editions of every book that has some, read from the private bucket's folder listing (saved `--held-file`, or listed live with CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID) and each
 * `edition-*.json` through `readObject(key)`. A book whose edition file is unreadable, broken or names a file the folder lacks is left out (strict). Any failure of the listing itself returns `{}`
 * (strict for every book) and is named in a warning line: a guess would let a hidden language through. No credentials and no held file: `{}` without a warning (the rule of today).
 */
export async function readBookEditions(args, { env = process.env, fetchFn = fetch, readObject = readEditionObject, warn = (text) => console.warn(text) } = {}) {
  const heldFile = valueOf(args, '--held-file');
  if (heldFile === null && !(env.CLOUDFLARE_API_TOKEN && env.CLOUDFLARE_ACCOUNT_ID)) return {};
  try {
    const folders = heldFromJson(heldFile === null ? await listHeldFromBucket(env, fetchFn) : readJsonFile(heldFile));
    const found = {};
    for (const [id, held] of Object.entries(folders).filter(([, one]) => one.editions.length > 0)) {
      const skipped = [];
      const names = held.editions.map((stamp) => `edition-${stamp}.json`);
      const editions = await readEditions(names, workerHeldOf(held), async (name) => JSON.parse(await readObject(`${STORIES_PREFIX}${id}/${name}`)), skipped);
      if (skipped.length === 0) found[id] = editions;
      else warn(`::warning::${id}: edition file(s) ${skipped.join(', ')} unreadable or incomplete, so this book is checked as strictly as before.`);
    }
    return found;
  } catch (error) {
    warn(`::warning::The editions could not be read (${error instanceof Error ? error.message : String(error)}), so every book is checked as strictly as before.`);
    return {};
  }
}

/** One object of the private bucket as text (wrangler, read-only); an error throws. */
function readEditionObject(key) {
  const { command, args } = wranglerCommand(['r2', 'object', 'get', `${BUCKET_NAME}/${key}`, '--remote', '--pipe']);
  const result = spawnSync(command, args, { encoding: 'utf8', env: process.env });
  if (result.status !== 0) throw new Error(`reading ${key} failed: ${`${result.stdout}${result.stderr}`.trim().slice(-200)}`);
  return result.stdout;
}

// ---- Slice 804 B2: the read-back of the live list after a publish ----

/**
 * Pure: every paid book of the live list that offers no preview, or no preview sound for a language it has sound in. One line per book, naming what is missing; an empty array means the list is whole.
 * A book counts as paid when its list entry says `access: "paid"` (the Worker's list always carries it).
 */
export function previewReadBackProblems(live) {
    return live.filter((story) => story.access === 'paid').flatMap((story) => {
        const name = `${story.title ?? story.id} (${story.id})`;
        if (!story.previewUrl) return [`${name}: the live list offers no preview at all (no previewUrl).`];
        const missing = Object.keys(story.audio ?? {}).filter((language) => !story.previewAudio?.[language]);
        return missing.length === 0 ? [] : [`${name}: the live list offers a preview with no preview sound for ${missing.join(', ')}.`];
    });
}

/** The read-back, runnable by hand (read-only): `node .github/scripts/check-hidden-packs.mjs --read-back [--live-file <api json>]`; the publish job runs it after the publish. Unreadable list: throws. */
export async function readBack(args, { env = process.env, fetchFn = fetch, wait = (ms) => new Promise((done) => setTimeout(done, ms)) } = {}) {
    const liveFile = valueOf(args, '--live-file');
    if (liveFile) return previewReadBackProblems(liveFromApi(readJsonFile(liveFile)));
    // The Worker may answer from a list up to 5 minutes old (as `--verify` of publish-store-books.mjs allows for): a list with gaps is read again before it is called red.
    let found = [];
    for (let attempt = 1; attempt <= READ_BACK_TRIES; attempt++) {
        found = previewReadBackProblems(liveFromApi(await fetchJson(latestList(env), fetchFn, wait)));
        if (found.length === 0 || attempt === READ_BACK_TRIES) break;
        await wait(READ_BACK_WAIT_MS);
    }
    return found;
}

// ---- reading the inputs ----

/** Slice 806 A3: the newest books (a list with no schema would give the apps that send none their older editions). */
const latestList = (env) => `${env.STORE_API_URL || STORE_API_URL}?schema=latest`;

async function fetchJson(url, fetchFn, wait) {
  let last;
  for (let attempt = 1; attempt <= FETCH_TRIES; attempt++) {
    try {
      const response = await fetchFn(`${url}${url.includes('?') ? '&' : '?'}t=${Date.now()}`, { headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
      if (!response.ok) throw new Error(`answered ${response.status}`);
      return await response.json();
    } catch (error) {
      last = error;
      if (attempt < FETCH_TRIES) await wait(RETRY_WAIT_MS);
    }
  }
  throw new Error(`${url} could not be read after ${FETCH_TRIES} tries (${last.message}), so the check stops rather than guess.`);
}

const valueOf = (args, flag, fallback = null) => (args.includes(flag) ? args[args.indexOf(flag) + 1] : fallback);
const readJsonFile = (path) => JSON.parse(readFileSync(path, 'utf8'));

function readCurrent(args) {
  const current = versionIn(readFileSync(valueOf(args, '--source', SCHEMA_FILE), 'utf8'));
  if (current === null) throw new Error('ReaderSchema.Version could not be read from the source.');
  return current;
}

async function readMinimums(args, env, fetchFn, wait) {
  const configFile = valueOf(args, '--config-file');
  return minimumsFromConfig(configFile ? readJsonFile(configFile) : await fetchJson(env.APP_CONFIG_URL || APP_CONFIG_URL, fetchFn, wait));
}

/** Slice 806 A2: the readers older than the current one that the minimums still allow, as `1,2,3`. Anything unreadable throws, so a guess never leaves a reader untested. */
export async function allowedText(args, { env = process.env, fetchFn = fetch, wait = (ms) => new Promise((done) => setTimeout(done, ms)), tags = gitTags, schema = schemaAtTag } = {}) {
  const current = readCurrent(args);
  const minimums = await readMinimums(args, env, fetchFn, wait);
  return allowedReaders(readersByTag(tags(), schema), minimums, current).map((one) => one.reader).filter((reader) => reader < current).join(',');
}

async function readInputs(args, env, fetchFn, wait, readBooks) {
  const verdictPath = valueOf(args, '--reader-verdict');
  if (!verdictPath) throw new Error('--reader-verdict <file> is required: BookBuilder check-schema --verdict says which older apps each sound pack is listed for.');
  const liveFile = valueOf(args, '--live-file');
  return {
    current: readCurrent(args),
    verdict: readerVerdictFrom(readFileSync(verdictPath, 'utf8')),
    live: liveFromApi(liveFile ? readJsonFile(liveFile) : await fetchJson(latestList(env), fetchFn, wait)),
    minimums: await readMinimums(args, env, fetchFn, wait),
    exceptions: exceptionsFrom(readFileSync(valueOf(args, '--exceptions', EXCEPTIONS_FILE), 'utf8')),
    books: readBooks(),
  };
}

/** The whole check: the problem lines (an empty array: the publish may go on). Anything unreadable throws. */
export async function check(args, { env = process.env, fetchFn = fetch, wait = (ms) => new Promise((done) => setTimeout(done, ms)), tags = gitTags, schema = schemaAtTag, readBooks = readContentBooks, readObject = null } = {}) {
  const inputs = await readInputs(args, env, fetchFn, wait, readBooks);
  const table = readersByTag(tags(), schema);
  const metaPath = valueOf(args, '--meta');
  const counts = countsWith(await readBookEditions(args, { env, fetchFn, ...(readObject ? { readObject } : {}) }));
  return metaPath ? checkMetaFile({ ...inputs, table, metaPath, counts, id: String(valueOf(args, '--id', '')).toLowerCase() }) : hiddenProblems({ ...inputs, table, counts });
}

async function runCheck(args) {
  const readingBack = args.includes('--read-back');
  const found = readingBack ? await readBack(args) : await check(args);
  for (const text of found) console.error(`::error::${text}`);
  if (found.length === 0) console.log(readingBack ? 'read-back passed: every paid book offers a preview and a preview sound for every language it has sound in.' : 'check-hidden-packs passed: no sound language is hidden from a reader the app minimum still allows, except the tracked exceptions.');
  process.exitCode = found.length === 0 ? 0 : 1;
}

if (isEntryPoint(import.meta.url)) {
  try {
    const args = process.argv.slice(2);
    if (args.includes('--print-allowed')) console.log(await allowedText(args));
    else await runCheck(args);
  } catch (error) {
    console.error(`::error::${error instanceof Error ? error.message : String(error)}`);
    process.exitCode = 1;
  }
}
