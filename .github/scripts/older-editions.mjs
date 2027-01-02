// Slice 806 A6: rebuilding OLDER editions for the fill. READ-ONLY: nothing in this file writes to a bucket or to the content repo.
//
// An edition is text, sounds and preview that belong together (Slice 313): an older one is planned only when it is a real earlier state of a book, never a mix.
// Sources, both read-only:
//   (a) the committed pack records (`audio-cast.json` `audioPacks` and `book.json` `version`) in the git history of the private content repo (`<stem>/audio-cast.json` at its root), read with
//       `git log` and `git show`. A record with no `schema` was made for reader 1.
//   (b) the files the private downloads bucket holds (a folder listing: `{ "<book id>": [{ "name": "story-v3.dino", "size": 123 }, ...] }`), from a saved file or listed live through the
//       Cloudflare API (`listHeldFromBucket`, GET only). An older state is usable only when EVERY file it needs is held.
// The id of an older edition sorts older than today's and than every edition already in the folder, so the server never prefers it to a newer readable one (decision 9).
import { execFileSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

import { chooseEdition } from '../../worker/book-editions.ts';
import { editionStamp } from './publish-store-books.mjs';

const CLOUDFLARE_API = 'https://api.cloudflare.com/client/v4';
export const DOWNLOADS_BUCKET = 'readthestupidtext-downloads';
export const STORIES_PREFIX = 'dinoreader/stories/';
const LANGUAGE = '[a-z]{2,3}(?:-[a-z0-9]{2,8})?';
const PACKAGE_FILE = /^story-v(\d+)\.dino$/;
const HD_FILE = /^story-v(\d+)\.hd\.dino$/;
const QUICK_FILE = /^story-v(\d+)\.quick\.dino$/;
const AUDIO_FILE = new RegExp(`^audio-(${LANGUAGE})-v(\\d+)\\.zip$`);
const PREVIEW_FILE = /^preview-v(\d+)\.dino$/;
const PREVIEW_AUDIO_FILE = new RegExp(`^preview-audio-(${LANGUAGE})-v(\\d+)\\.zip$`);
const EDITION_NAME = /^edition-(\d{8}T\d{6}Z)\.json$/;
const STEP_MS = 1000;
const LIST_PAGE = 1000;

// ---- held files ----

/** Pure: one book's folder listing (`[{ name, size }]`) as what it holds: package sizes by version, sound versions by language, the preview, and the stamps of its edition files. */
export function heldOfListing(files) {
    const held = { packages: new Map(), hd: new Map(), quick: new Map(), audio: {}, preview: new Set(), previewAudio: {}, editions: [] };
    for (const { name, size = null } of files) {
        const at = (pattern) => pattern.exec(name);
        if (at(PACKAGE_FILE)) held.packages.set(Number(at(PACKAGE_FILE)[1]), size);
        else if (at(HD_FILE)) held.hd.set(Number(at(HD_FILE)[1]), size);
        else if (at(QUICK_FILE)) held.quick.set(Number(at(QUICK_FILE)[1]), size);
        else if (at(AUDIO_FILE)) (held.audio[at(AUDIO_FILE)[1]] ??= new Set()).add(Number(at(AUDIO_FILE)[2]));
        else if (at(PREVIEW_FILE)) held.preview.add(Number(at(PREVIEW_FILE)[1]));
        else if (at(PREVIEW_AUDIO_FILE)) (held.previewAudio[at(PREVIEW_AUDIO_FILE)[1]] ??= new Set()).add(Number(at(PREVIEW_AUDIO_FILE)[2]));
        else if (at(EDITION_NAME)) held.editions.push(at(EDITION_NAME)[1]);
    }
    return held;
}

/** Pure: `{ id: held }` from a saved held file (`{ id: [{ name, size }] }`); anything else throws, so a repeat run never reads a half-made file. */
export function heldFromJson(body) {
    if (body === null || typeof body !== 'object' || Array.isArray(body)) throw new Error('The held-files file must be an object of book id to a list of { name, size }.');
    return Object.fromEntries(Object.entries(body).map(([id, files]) => {
        if (!Array.isArray(files) || files.some((file) => typeof file?.name !== 'string')) throw new Error(`The held files of ${id} are not a list of { name, size }.`);
        return [id.toLowerCase(), heldOfListing(files)];
    }));
}

/** Pure: a bucket listing's keys (`dinoreader/stories/<id>/<file>` with a size) grouped to `{ id: [{ name, size }] }`. */
export function groupListing(objects) {
    const folders = {};
    for (const { key, size } of objects) {
        const [id, ...rest] = String(key).slice(STORIES_PREFIX.length).split('/');
        if (!String(key).startsWith(STORIES_PREFIX) || rest.length !== 1 || !/^[0-9a-f]{32}$/.test(id)) continue;
        (folders[id] ??= []).push({ name: rest[0], size: Number.isInteger(size) ? size : null });
    }
    return folders;
}

/** Reads (GET only) the whole private downloads bucket listing through the Cloudflare API; any answer that is not 2xx throws, so a half list is never used. `fetchFn` is injectable. */
export async function listHeldFromBucket(env, fetchFn = fetch) {
    if (!env.CLOUDFLARE_API_TOKEN || !env.CLOUDFLARE_ACCOUNT_ID) throw new Error('CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are needed to list the bucket (or give --held-file).');
    const base = `${CLOUDFLARE_API}/accounts/${env.CLOUDFLARE_ACCOUNT_ID}/r2/buckets/${DOWNLOADS_BUCKET}/objects`;
    const objects = [];
    let cursor = null;
    do {
        const query = `prefix=${encodeURIComponent(STORIES_PREFIX)}&per_page=${LIST_PAGE}${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ''}`;
        const response = await fetchFn(`${base}?${query}`, { headers: { Authorization: `Bearer ${env.CLOUDFLARE_API_TOKEN}` } });
        if (!response.ok) throw new Error(`listing ${DOWNLOADS_BUCKET} answered ${response.status}`);
        const body = await response.json();
        objects.push(...(body?.result ?? []));
        cursor = typeof body?.result_info?.cursor === 'string' && body.result_info.cursor !== '' ? body.result_info.cursor : null;
    } while (cursor !== null);
    return groupListing(objects);
}

// ---- the committed records in the content repo's history ----

const whole = (value) => (Number.isInteger(value) && value > 0 ? value : null);

/** Pure: a committed `audioPacks` record as the fields an edition keeps. No `schema` on the record: reader 1 (the fields a pack built before readers existed lists as). */
export function packOfRecord(record) {
    const version = whole(record?.version ?? record?.Version);
    if (version === null) return null;
    const schema = record.schema ?? record.Schema;
    const read = (name) => schema?.[name] ?? schema?.[name.charAt(0).toLowerCase() + name.slice(1)];
    const pack = { version };
    const bytes = whole(record.bytes ?? record.Bytes);
    if (bytes !== null) pack.bytes = bytes;
    const seconds = whole(record.listenSeconds ?? record.ListenSeconds);
    if (seconds !== null) pack.listenSeconds = seconds;
    const take = whole(record.listenTake ?? record.ListenTake);
    if (seconds !== null && take !== null) pack.listenTake = take;
    pack['Schema-version'] = whole(read('Schema-version')) ?? 1;
    pack['Compatibility-Schema-Versions'] = (read('Compatibility-Schema-Versions') ?? []).filter((one) => whole(one) !== null);
    return pack;
}

/** Pure: the state one commit holds, `{ sha, time, version, audio }`, or null when either file is missing, unreadable or holds no usable version. */
export function stateOf({ sha, time }, bookText, castText) {
    try {
        const version = whole(JSON.parse(bookText).version);
        const records = JSON.parse(castText).audioPacks ?? {};
        const audio = Object.fromEntries(Object.entries(records).map(([language, record]) => [language, packOfRecord(record)]));
        return version === null || Object.values(audio).some((pack) => pack === null) ? null : { sha, time, version, audio };
    } catch {
        return null; // no-fallback: an unreadable state is one the plan cannot use; it is counted as "no record" in the report
    }
}

/** The states of one book in the content repo, newest first, each different from the one after it. `run` is git's runner (injectable). Throws when git cannot be read. */
export function readStates(contentRepo, stem, run = execFileSync) {
    const git = (...args) => String(run('git', ['-C', contentRepo, ...args], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 64 * 1024 * 1024 }));
    const book = `${stem}/book.json`;
    const cast = `${stem}/audio-cast.json`;
    const log = git('log', '--format=%H%x09%cI', '--', book, cast).split('\n').filter(Boolean).map((line) => line.split('\t'));
    const show = (sha, path) => {
        try {
            return git('show', `${sha}:${path}`);
        } catch {
            return null; // no-fallback: the file did not exist at that commit
        }
    };
    const states = log.map(([sha, time]) => ({ sha, time, texts: [show(sha, book), show(sha, cast)] }))
        .map(({ sha, time, texts }) => (texts.includes(null) ? null : stateOf({ sha, time }, ...texts))).filter((state) => state !== null);
    return states.filter((state, at) => at === 0 || key(state) !== key(states[at - 1]));
}

/** `{ <book id>: stem }` of the books at the head of the content repo's working tree (`<stem>/book.json` with an `id`). */
export function stemsById(contentRepo) {
    const stems = {};
    for (const entry of readdirSync(contentRepo, { withFileTypes: true })) {
        const path = join(contentRepo, entry.name, 'book.json');
        if (!entry.isDirectory() || !existsSync(path)) continue;
        const id = JSON.parse(readFileSync(path, 'utf8')).id;
        if (typeof id === 'string') stems[id.toLowerCase()] = entry.name;
    }
    return stems;
}

const key = (state) => JSON.stringify([state.version, state.audio]);

// ---- turning a state into an edition, and planning ----

/** Pure: the edition a state is, and the files it needs that the folder does not hold. `paid` says the book needs a preview (`previewWanted`: its sound versions are the packs'). */
export function editionOfState(state, held, paid) {
    const missing = [];
    const need = (ok, name) => ok || missing.push(name);
    need(held.packages.has(state.version), `story-v${state.version}.dino`);
    for (const [language, pack] of Object.entries(state.audio)) need(held.audio[language]?.has(pack.version) === true, `audio-${language}-v${pack.version}.zip`);
    let preview = null;
    if (paid) {
        const sounds = Object.fromEntries(Object.entries(state.audio).map(([language, pack]) => [language, pack.version]));
        need(held.preview.has(state.version), `preview-v${state.version}.dino`);
        for (const [language, version] of Object.entries(sounds)) need(held.previewAudio[language]?.has(version) === true, `preview-audio-${language}-v${version}.zip`);
        preview = { version: state.version, audio: sounds };
    }
    const edition = {
        editionFormat: 1, version: state.version, formatVersion: 1, bytes: held.packages.get(state.version) ?? null,
        hdBytes: held.hd.get(state.version) ?? null, quickBytes: held.quick.get(state.version) ?? null, preview, audio: state.audio,
    };
    return { edition, missing };
}

/** Pure: ids for the older editions, newest first: each is its commit time, but strictly older than `floorIso` and than the one before it, one second apart when they would meet. */
export function olderIds(times, floorIso) {
    let cap = new Date(floorIso).getTime() - STEP_MS;
    return times.map((time) => {
        const at = Math.min(new Date(time).getTime(), cap);
        cap = at - STEP_MS;
        return editionStamp(new Date(at).toISOString());
    });
}

/** Pure: `20270101T211330Z` back to an ISO time. */
export const isoOfStamp = (stamp) => stamp.replace(/^(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})Z$/, '$1-$2-$3T$4:$5:$6Z');

const sameFiles = (a, b) => a.version === b.version && JSON.stringify(a.audio) === JSON.stringify(b.audio);
const readsAny = (edition, language, schema) => {
    const pack = edition.audio[language];
    return pack !== undefined && ((pack['Schema-version'] ?? 1) === schema || (pack['Compatibility-Schema-Versions'] ?? []).includes(schema));
};

/**
 * Pure: for one book the older editions to write and what is still left. `live` is today's edition (as `editionOfListItem` makes it) with its id `liveId`; `states` newest first;
 * `held` what the folder holds. Returns `{ write: [{ id, edition, from }], left: [{ book, language, schema, why }] }`.
 * An older edition is written only when `chooseEdition` (decision 9, the same function the Worker runs) would pick it for an allowed schema, so none is written that no reader would get.
 */
export function planOlderEditions({ id, live, liveId, paid, states, held, allowed, now }) {
    const candidates = states.map((state) => ({ state, ...editionOfState(state, held, paid) })).filter(({ state }) => !sameFiles(state, live));
    const usable = candidates.filter(({ missing }) => missing.length === 0);
    const floor = new Date(Math.min(...[now, ...held.editions.map(isoOfStamp)].map((time) => new Date(time).getTime()))).toISOString();
    const ids = olderIds(usable.map(({ state }) => state.time), floor);
    const older = usable.map((one, at) => ({ ...one, id: ids[at], edition: { ...one.edition, id: ids[at] } }));
    const all = [{ ...live, id: liveId }, ...older.map(({ edition }) => edition)];
    const chosen = new Set(allowed.map((schema) => chooseEdition(all, [schema])?.id).filter((one) => one !== undefined && one !== liveId));
    // a folder that already holds edition files was filled (or published since): a rerun writes nothing, so no older edition is ever written twice under a still older id
    const write = held.editions.length > 0 ? [] : older.filter(({ id: one }) => chosen.has(one)).map(({ id: one, edition, state }) => ({ id: one, edition: withoutId(edition), from: state.sha }));
    return { write, left: leftOver({ id, live, liveId, all, candidates, allowed, states }) };
}

const withoutId = ({ id: _id, ...rest }) => rest;

function leftOver({ id, live, liveId, all, candidates, allowed, states }) {
    return Object.keys(live.audio).flatMap((language) => allowed.flatMap((schema) => {
        const chosen = chooseEdition(all, [schema]);
        if (chosen !== null && readsAny(chosen, language, schema)) return [];
        return [{ book: id, language, schema, why: whyLeft({ language, schema, candidates, states }) }];
    }));
}

function whyLeft({ language, schema, candidates, states }) {
    const readers = candidates.filter(({ state }) => readsAny(state, language, schema));
    if (states.length === 0) return 'no record of this book in the content repo history';
    if (readers.length === 0) return 'no older record reads it';
    const whole = readers.find(({ missing }) => missing.length === 0);
    return whole === undefined ? `files not held: ${[...new Set(readers[0].missing)].join(', ')}` : 'an older edition reads it but would lose a language a newer one has (decision 9)';
}

/** Pure: a folder's held files in the shape the Worker's `readEditions` takes (lists of versions). */
export function workerHeldOf(held) {
    const lists = (record) => Object.fromEntries(Object.entries(record).map(([language, set]) => [language, [...set]]));
    return { packages: [...held.packages.keys()], hd: [...held.hd.keys()], quick: [...held.quick.keys()], audio: lists(held.audio), preview: [...held.preview], previewAudio: lists(held.previewAudio) };
}
