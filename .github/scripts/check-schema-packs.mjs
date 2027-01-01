#!/usr/bin/env node
// Slice 718 item 1: a release that raises ReaderSchema.Version must not reach testers before the sound packs for that version are
// in the store (Dino 1.149.11 offered no book sound for about 6 hours). Reads the live story list the app reads and applies the
// app's own rule (BookSchema.Supports): a pack counts when its `Schema-version` equals the app's number or its
// `Compatibility-Schema-Versions` lists it; a pack with no such field is version 1. Every pack under a listed story's `audio` must
// count, and there must be at least one. `previewAudio` carries no schema fields and is not checked.
//
// Usage: node .github/scripts/check-schema-packs.mjs [--list-url <url>] [--source <ReaderSchema.cs>]
import { readFileSync } from 'node:fs';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

export const LIST_URL = 'https://dinoreader.sirous.uk/api/stories?schema=latest'; // Slice 806 A3: the newest books, whatever an older app is given
export const SCHEMA_FILE = 'src/Dino/DinoReader.Core/ReaderSchema.cs';
const VERSION_FIELD = 'Schema-version';
const COMPATIBILITY_FIELD = 'Compatibility-Schema-Versions';
const FIRST_VERSION = 1;
const FETCH_TIMEOUT_MS = 60_000;

/** Pure: the number in `public const int Version = <n>;` of ReaderSchema.cs, or null. */
export function versionIn(source) {
  const found = /public\s+const\s+int\s+Version\s*=\s*(\d+)\s*;/.exec(source);
  return found ? Number(found[1]) : null;
}

const numberOf = (value) => (Number.isInteger(value) && value >= FIRST_VERSION ? value : null);

/** Pure: whether a pack's fields say the reader numbered `app` reads it (missing fields mean version 1, no older reader). */
export function supports(pack, app) {
  const version = numberOf(pack?.[VERSION_FIELD]) ?? FIRST_VERSION;
  const listed = Array.isArray(pack?.[COMPATIBILITY_FIELD]) ? pack[COMPATIBILITY_FIELD].map(numberOf) : [];
  return version === app || listed.includes(app);
}

/** Pure: every pack of the list as `{ story, language, pack }`. */
function packsOf(list) {
  return (list.stories ?? []).flatMap((story) => Object.entries(story.audio ?? {}).map(([language, pack]) => ({ story: story.id, language, pack })));
}

const HOW = 'Publish the books (dino-store.yml), then rerun the failed jobs of this same run.';

/** Pure: the problems with a story list for the reader numbered `app`; an empty array means the release may go on. */
export function problems(list, app) {
  if (!Number.isInteger(app)) return ['ReaderSchema.Version could not be read from the source.'];
  if (!list || !Array.isArray(list.stories)) return ['The story list is not a list of stories.'];
  const packs = packsOf(list);
  if (packs.length === 0) return [`The live story list has no sound pack at all, so reader ${app} would offer no book sound. ${HOW}`];
  const missing = packs.filter(({ pack }) => !supports(pack, app)).map(({ story, language }) => `${story}/${language}`);
  if (missing.length === 0) return [];
  return [`${missing.length} of ${packs.length} sound packs are not published for reader ${app}: ${missing.join(', ')}. ${HOW}`];
}

async function readList(url) {
  const response = await fetch(url, { signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
  if (!response.ok) throw new Error(`${url} answered HTTP ${response.status}`);
  return response.json();
}

/** The failures of a whole check (a failed or malformed read counts), never throws. */
export async function check({ source, url = LIST_URL, read = readList }) {
  try {
    return problems(await read(url), versionIn(source));
  } catch (error) {
    return [`The live story list could not be read: ${error.message}`];
  }
}

/** The wait between two asks of the live list, and how many asks in all (the first plus one a minute for 30 minutes): the few minutes of `publish-store-books.mjs --refresh-readers` must never fail a release (Slice 800 B2). */
export const RETRY_WAIT_MS = 60_000;
export const RETRY_TRIES = 31;

/** `check`, asked again after a wait while it finds a problem (a pack not yet listed, or a list that could not be read); the last answer stands, so the failure names the packs still missing. `progress(attempt, found)` is told each failed ask. */
export async function checkWithRetry({ tries = RETRY_TRIES, waitMs = RETRY_WAIT_MS, sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms)), progress = () => {}, ...options }) {
  let found = await check(options);
  for (let attempt = 1; found.length > 0 && attempt < tries; attempt += 1) {
    progress(attempt, found);
    await sleep(waitMs);
    found = await check(options);
  }
  return found;
}

if (isEntryPoint(import.meta.url)) {
  const args = process.argv.slice(2);
  const option = (name, fallback) => (args.includes(name) ? args[args.indexOf(name) + 1] : fallback);
  const progress = (attempt, found) => console.log(`::notice::Ask ${attempt} of ${RETRY_TRIES}: not ready yet, asking again in ${RETRY_WAIT_MS / 1000} s. ${found[0]}`);
  const found = await checkWithRetry({ source: readFileSync(option('--source', SCHEMA_FILE), 'utf8'), url: option('--list-url', LIST_URL), progress });
  for (const line of found) console.error(`::error::${line}`);
  if (found.length === 0) console.log('check-schema-packs passed: every live sound pack is published for this reader.');
  // Not process.exit(): right after a fetch it crashes node on Windows (libuv assertion in async.c), so node ends by itself.
  process.exitCode = found.length === 0 ? 0 : 1;
}
