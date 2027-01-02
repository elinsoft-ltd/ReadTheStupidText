#!/usr/bin/env node
/**
 * Publishes the free Dino Reader store books (Slice 158, Decision 163) to the downloads R2 bucket, so a merged
 * version bump reaches `dinoreader.sirous.uk/api/stories` without anyone running tools/dino/upload-store-story.ps1.
 *
 * It compares the built folders (`artifacts/store/<id>/meta.json`, built by `dotnet run --project
 * tools/dino/DinoReader.BookBuilder -- build` from `content/dino/`) with the LIVE list every run, not with the git diff: a cancelled
 * run or a missed book is caught by the next one. A book is uploaded only when its built version is higher than
 * the live one (or it is not live at all).
 *
 * Same rules as the hand upload: cover first, then the package, `meta.json` LAST (the Worker lists a folder only
 * when meta.json and a package are both there, so a half upload is never offered); an existing
 * `story-v<n>.dino` is never overwritten (its upload is skipped, the meta still goes up); a lower version than
 * live is never uploaded.
 *
 * Slice 192: a book at the SAME version as live also gets its `meta.json` (only that file, never a package) uploaded when
 * the built one differs in content from the one in the bucket, because store metadata (credit lines) is listing data, not
 * book content, and must not cost every device a re-download through a version bump.
 *
 * Slice 239: adding, changing or deleting a store story needs no version stamp and no app build.
 *   --live-state <file>  (BEFORE the build) writes the live store's `{ <id>: { version, contentHash } }` (hash from each live meta.json, null for a book published
 *                        before the hash existed), which `BookBuilder build --live <file>` turns into versions: unchanged hash = the live version (nothing to upload),
 *                        changed or unhashed = max(book.json version, 1 + the highest of live and every story-v<n>.dino found in the bucket), so an existing package is never reused
 *                        or overwritten; meta.json goes up last, so a half-finished run leaves live meta behind its content and the next run publishes at a new version.
 *                        wrangler cannot list a bucket, so the packages are found by probing upward from the live version until PROBE_WINDOW versions in a row are absent.
 *   --audio-behind       (Slice 265, BEFORE the build) prints `<book stem> <language>` for each audio pack in a book's audio-cast.json `audioPacks` that the live /api/stories `audio` lacks (or lists lower),
 *                        so the workflow pulls those books' clips from the content store (one `content.mjs pull`, Slice 675) and runs `BookBuilder build-audio` for those languages. Their zips then go up before the cover, package and meta.json,
 *                        never overwriting an existing object (the same version is the same bytes). Slice 409: `<book stem> <language> track` marks a pack that is live without its listening track: the committed
 *                        track (built on the PC, pushed to the content store) is staged and uploaded, no clip is fetched and nothing is re-zipped.
 *   --audio-verdict <file>  (Slice 277, REQUIRED by --audio-behind and by every uploading run) the JSON `BookBuilder check-audio --verdict <file>` wrote. Fail closed: a book is published only when the file
 *                        holds a complete verdict for its id; a missing or unreadable file, or a book not in it, or one with a gap (a language with no pack, a sentence with no clip, a stale or empty clip)
 *                        builds no pack and uploads nothing, not even its meta.json. The other books go on and the run fails at the end naming it. A --dry-run may leave the flag out.
 *   Package versions are never reused: right before uploading story-v<n>.dino of a hashed (pipeline-managed) book, the bucket is asked whether that exact object exists; if it does the built package
 *   is renamed to n+1 and meta.json rewritten (up to MAX_VERSION_BUMPS, then the book fails and no meta goes up). This makes the probe window's gap harmless. Only after that the package, then meta.json LAST.
 *   Previews (Slice 804 A): with --by-book, a paid book's free 2-page preview (`preview-v<n>.dino` at the settled story version and `preview-audio-<lang>-v<n>.zip` for every pack version its meta.json lists) is built where the
 *                        private bucket lacks it and uploaded there only (never the public copy) BEFORE that book's meta.json, in the same per-book step (also for a live book that is otherwise up to date). A preview that cannot be built or sent
 *                        leaves that book unpublished and named (the job ends red); the next book still goes. There is no limit of books per run.
 *   --delist             (dino-store.yml passes it on every run; the guards below make that safe) a live story whose content folder is gone loses its listing, i.e. its meta.json only (packages stay for installed copies).
 *                        Only stories this pipeline manages (the live meta.json carries a contentHash) and whose id has no content folder at all (an invalid book is skipped, not delisted) are delisted.
 *                        The ids are logged first (the dry-run line), then deleted; more than MAX_DELETIONS ids, or half the live list, is refused (a broken checkout, not a deletion).
 *
 * Usage: node publish-store-books.mjs [--dry-run] [--verify] [--delist] [--live-state <file>] [--root <store folder>] [--live-file <api json>]
 *   (no flag)   upload what is behind (with --delist, then delist what has no content folder); fails when CLOUDFLARE_API_TOKEN is unset
 *   --by-book   (Slice 711 B, dino-store.yml) one book at a time: pull its files from the content store, build all its packs, `build <stem> --live`, upload it, then the next (books with audio behind first).
 *               A book with a pack that fails, or that did not build, is not written at all; a failed book is named and the others go on. Needs --behind <the --audio-behind lines>, --started <epoch seconds>,
 *               --stop-after-minutes <n> (no new book starts after that; what is left is named), --build-errors <file>, --bucket-state, --audio-verdict; the content store read key is in the env.
 *               Exits 0 and writes `ran built audio_failed build_status failed left` to GITHUB_OUTPUT; the workflow's last steps fail the job from them.
 *               Refuses --dry-run. BookBuilder's output is shown (and kept in --build-errors) only with the book sentences hidden: the log is public.
 *   --reader-verdict <file> (Slice 801, REQUIRED by --refresh-readers and by every uploading run) the JSON `BookBuilder check-schema --verdict <file>` wrote: which older readers read the whole story of each pack. Every meta.json
 *               a run writes lists them in `Compatibility-Schema-Versions` beside the pack's own strict list (the zip and its record keep the strict one); a book with a pack the file does not hold at that version is refused.
 *   --refresh-readers (Slice 801, BEFORE the book loop) adds those readers to the packs that are live now, by re-sending meta.json alone with only that field changed. A live pack that is not the committed one is listed only when
 *               the manifest in its zip has the committed story clips. Slice 800 B1: with --audio-verdict, a pack that IS the committed one (live version and size equal its audio-cast.json record's) in a complete book also gets the record's
 *               two reader fields (never lowered or removed; no zip, track, package or preview is sent); no or unreadable verdict raises nothing. Writes `refreshed` to GITHUB_OUTPUT. With --dry-run it reads the live list and the zips,
 *               names each meta.json it would re-send and writes nothing.
 *   --sync-tables (Slice 786 A4) ask the Worker to update its book tables now: POST <STORE_API_URL>/sync with BOOK_SYNC_TOKEN; fails with one clear line otherwise
 *   --dry-run  print the plan, upload nothing, need no token
 *   --verify    fail when any built book is still behind the live list (retried: the Worker may answer from a list up to 5 minutes old and refresh it after)
 * Env: STORE_API_URL (default https://dinoreader.sirous.uk/api/stories), CLOUDFLARE_API_TOKEN, CLOUDFLARE_ACCOUNT_ID.
 */

import { createHash } from 'node:crypto';
import { appendFileSync, cpSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, renameSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { isSoldOneByOne } from './books-sold-one-by-one.mjs';
import { fetchOne, inParallel } from './fetch-live-audio-packs.mjs';
import { HIDDEN, LINE_HIDDEN, hideBookText } from './hide-book-text.mjs';
import { BUCKET_NAME, publishedStateFrom,wranglerArgs, wranglerCommand, wranglerDeleteArgs } from './r2-wrangler.mjs';

export const STORE_API_URL = 'https://dinoreader.sirous.uk/api/stories';
export const APP_CONFIG_URL = 'https://dinoreader.sirous.uk/api/app-config';
const APP_CONFIG_ATTEMPTS = 3;
const APP_CONFIG_WAIT_MS = 2000;
const KEY_PREFIX = 'dinoreader/stories';
const META_FILE = 'meta.json';
const COVER_FILE = 'cover.jpg';
const STORY_ID_PATTERN = /^[0-9a-f]{32}$/;
const AUDIO_PACK_FILE = /^audio-[a-z]{2,3}(?:-[a-z0-9]{2,8})?-v\d+\.zip$/;
const LISTEN_TRACK_FILE = /^listen-[a-z]{2,3}(?:-[a-z0-9]{2,8})?-v\d+(?:-t\d+)?\.m4a$/; // Slice 281; Slice 771 E3: an optional take
const LISTEN_TRACK_KEY_PARTS = /\/([0-9a-f]{32})\/listen-([a-z]{2,3}(?:-[a-z0-9]{2,8})?)-v(\d+)(?:-t(\d+))?\.m4a$/;
const TRACK_ONLY = 'track'; // Slice 409: third word of an --audio-behind line whose pack is live (only the committed listening track goes up)
const AUDIO_CAST_FILE = 'audio-cast.json';
const VERIFY_ATTEMPTS = 7;
const FETCH_TIMEOUT_MS = 30000;
const VERIFY_WAIT_MS = 20000;
/** More delistings than this in one run is refused (Slice 239): it means the build saw too few content folders. */
export const MAX_DELETIONS = 3;
/** Packages are probed upward until this many versions in a row are absent (wrangler cannot list a bucket). */
export const PROBE_WINDOW = 3;
/** Right before an upload, a package version found already in the bucket is moved up this many times at most (the probe can miss a package; a version is never reused). */
export const MAX_VERSION_BUMPS = 20;
const CONTENT_ROOT = 'content/dino';
const BOOK_FILE = 'book.json';
const STORE_KIND = 'store';
/** The kinds whose public files a run cleans when book.json makes the book paid: a paid starter that is not published in a run counts too (Slice 719). */
const CLEANED_KINDS = [STORE_KIND, 'starter'];

export const Outcome = { Upload: 'upload', UpToDate: 'upToDate', LiveNewer: 'liveNewer', Invalid: 'invalid', AudioGap: 'audioGap', NoAuthorNames: 'noAuthorNames' };

/**
 * Pure (Slice 277), the ONE rule for every write to R2: a book whose id has no complete audio verdict (`completeIds`, the ids that `BookBuilder check-audio --verdict` found complete: a pack in every
 * language, a clip for every sentence) changes NOTHING on R2, whatever its outcome (upload, upToDate meta refresh, audio packs): no meta.json, no pack, no cover. Its live copy stays as it is. Such a
 * book gets the outcome `audioGap`, which runUploads and runMetaRefresh skip, so the other books go on; the job then fails naming each one. The cost (a gap book's metadata change waits until its audio
 * is fixed) is accepted. Invalid and liveNewer books write nothing anyway and keep their outcome.
 */
export function refuseAudioGaps(plan, completeIds) {
    return plan.map((item) => (mayChangeOnR2(item.id, completeIds) || !WRITING_OUTCOMES.has(item.outcome) ? item : { ...item, outcome: Outcome.AudioGap }));
}

const WRITING_OUTCOMES = new Set([Outcome.Upload, Outcome.UpToDate]);

/** The 22 app languages every writer needs a name in (a copy of `LANGUAGES` in tools/dino/authors/author-names.mjs: the workflows that load this file check out no tools folder; a test keeps the two equal). */
export const AUTHOR_NAME_LANGUAGES = ['en', 'ar', 'da', 'de', 'es', 'fa', 'fi', 'fr', 'hi', 'it', 'ja', 'ko', 'nb', 'nl', 'pl', 'pt', 'ro', 'ru', 'sv', 'tr', 'uk', 'zh'];

/** The writers of a book's meta: `authors`, else the `author` line split at "&"; "Traditional" is nobody. */
function writersOf(meta) {
    const listed = meta.authors ?? (meta.author ? String(meta.author).split(/\s*&\s*/) : []);
    return listed.map((name) => String(name).trim()).filter((name) => name !== '' && name.toLowerCase() !== 'traditional');
}

/** The names the live list holds for a writer (language to name), of a live book or in its `writerNames`, or {}. */
function namesInList(live, writer, writerNames) {
    for (const held of [...live.map((story) => story.authorNames), writerNames]) {
        const hit = Object.entries(held ?? {}).find(([name]) => name.toLowerCase() === writer.toLowerCase());
        if (hit) return hit[1];
    }
    return {};
}

/**
 * Pure (Slice 776 A1): the writers of a book (meta's `authors`, else its `author` line; "Traditional" is nobody) that lack a name in some of the app's languages in the live list's `authorNames`,
 * `[{ writer, missing: [language...] }]`. A writer with no names at all misses every language. `live` is the list from liveFromApi; `writerNames` is its writers with no listed book.
 */
export function unnamedWriters(meta, live, writerNames) {
    return writersOf(meta ?? {}).map((writer) => {
        const names = namesInList(live, writer, writerNames);
        return { writer, missing: AUTHOR_NAME_LANGUAGES.filter((language) => names[language] === undefined) };
    }).filter((entry) => entry.missing.length > 0);
}

/** The one sentence that names the writer, the missing languages and the skill that fixes it. */
export function unnamedWritersMessage(id, unnamed) {
    const parts = unnamed.map((entry) => `${entry.writer} (missing ${entry.missing.join(' ')})`).join('; ');
    return `${id} not published: its writer has no names in the table author_names: ${parts}. Add them with the skill author-names (a writer with no live book: add --new-writer), then run this job again.`;
}

/**
 * Pure (Slice 776 A1): a book that would upload a version and whose writers lack names gets the outcome `noAuthorNames` (with `unnamed`), so nothing of it changes on R2 and the job names each one. `metaOf(id)` is the built meta or null.
 * `writerNames` is the list's top-level field (writerNamesFromApi). A list without it comes from a Worker older than the names, so nothing can be checked: the book goes on, with a warning.
 */
export function refuseUnnamedWriters(plan, live, metaOf, writerNames, warn = console.log) {
    return plan.map((item) => {
        if (item.outcome !== Outcome.Upload) return item; // a book that only refreshes its listing data changes no version
        const unnamed = unnamedWriters(metaOf(item.id), live, writerNames);
        if (unnamed.length === 0) return item;
        if (writerNames) return { ...item, outcome: Outcome.NoAuthorNames, unnamed };
        warn(`::warning::${item.id}: the live list carries no writer names yet, so the names of ${unnamed.map((entry) => entry.writer).join(', ')} were not checked. Run the skill author-names once the list carries them.`);
        return item;
    });
}

/** Pure (Slice 776 A1): the writers with names and no listed book, from the /api/stories body; null when the Worker is older than the names. */
export function writerNamesFromApi(body) {
    return body?.writerNames ?? null;
}

function builtMetaFor(root, id) {
    try {
        return JSON.parse(readFileSync(join(root, id, META_FILE), 'utf8'));
    } catch {
        return null; // an unreadable meta.json is the invalid outcome's business, not this check's
    }
}

/** Pure (Slice 277): whether a book may change anything on R2, from the verdict alone. refuseAudioGaps (uploads, meta refresh) and onlyCompleteBooks (audio packs) both decide through it. */
export function mayChangeOnR2(id, completeIds) {
    return completeIds.has(String(id).toLowerCase());
}

/** Pure (Slice 277): the audio records of the books that may change on R2 only, so no pack is built for a book that is refused anyway. */
export function onlyCompleteBooks(books, completeIds) {
    return books.filter((book) => mayChangeOnR2(book.id, completeIds));
}

/** Pure (Slice 277): every story id the verdict file mentions, complete or not; a refused id outside this set means the built id differs from book.json's. */
export function judgedAudioIds(text) {
    try {
        const books = JSON.parse(text).books;
        return new Set(Array.isArray(books) ? books.map((book) => book?.id).filter((id) => typeof id === 'string').map((id) => id.toLowerCase()) : []);
    } catch {
        return new Set();
    }
}

/** Pure (Slice 277): the message for the books refused, saying for each whether the check judged it incomplete or never saw its id. */
export function refusalMessage(refusedIds, judgedIds) {
    const unjudged = refusedIds.filter((id) => !judgedIds.has(String(id).toLowerCase()));
    const incomplete = refusedIds.filter((id) => judgedIds.has(String(id).toLowerCase()));
    const parts = [];
    if (incomplete.length > 0) parts.push(`Nothing changed on R2 for ${incomplete.join(', ')}: its audio is incomplete (see the check-audio step).`);
    if (unjudged.length > 0) parts.push(`Nothing changed on R2 for ${unjudged.join(', ')}: the verdict file has no entry for that story id (the built id differs from book.json's, or the check did not run).`);
    return parts.join(' ');
}

/**
 * Pure (Slice 277): the story ids a `check-audio --verdict` file calls complete: `{"books":[{"stem","id","complete":true,"gaps":[]}]}`. Anything unreadable, malformed or empty gives no id, so nothing
 * is published; an id that any entry calls incomplete (two stems sharing an id) is not complete.
 */
export function completeAudioIds(text) {
    try {
        const books = JSON.parse(text).books;
        if (!Array.isArray(books)) return new Set();
        const isComplete = (book) => typeof book?.id === 'string' && book.complete === true && Array.isArray(book.gaps) && book.gaps.length === 0 && !book.toolError;
        const lower = (id) => (typeof id === 'string' ? id.toLowerCase() : id);
        const incomplete = new Set(books.filter((book) => !isComplete(book)).map((book) => lower(book?.id)));
        return new Set(books.filter(isComplete).map((book) => lower(book.id)).filter((id) => !incomplete.has(id)));
    } catch {
        return new Set();
    }
}

/**
 * The complete-audio ids of the `--audio-verdict <file>` argument. A real (uploading) run requires the flag and throws without it; a missing or unreadable file gives an empty set (nothing is published).
 * Returns null only when `required` is false and the flag is absent (a dry run, which uploads nothing).
 */
export function completeIdsOf(args, required, read = (path) => readFileSync(path, 'utf8')) {
    const flag = args.indexOf('--audio-verdict');
    if (flag === -1 || !args[flag + 1]) {
        if (required) throw new Error('--audio-verdict <file> is required: a book is published only with a complete audio verdict from BookBuilder check-audio --verdict.');
        return null;
    }
    try {
        return completeAudioIds(read(args[flag + 1]));
    } catch {
        return new Set();
    }
}

/** The ids the `--audio-verdict <file>` file mentions at all (empty when the flag is absent or the file unreadable); only used to word the refusal. */
export function judgedIdsOf(args, read = (path) => readFileSync(path, 'utf8')) {
    const flag = args.indexOf('--audio-verdict');
    try {
        return flag === -1 ? new Set() : judgedAudioIds(read(args[flag + 1]));
    } catch {
        return new Set();
    }
}

export const packageName = (version) => `story-v${version}.dino`;

/** Slice 375 B: the high-res package of the same version, built beside the standard one only for a book with a complete high-res/ folder. */
export const hdPackageName = (version) => `story-v${version}.hd.dino`;

/** Slice 463: the quick package of the same version (448x600 pictures, the standard audio pack), a third copy of the book for a slow first download; built beside the standard one when the folder holds it. */
export const quickPackageName = (version) => `story-v${version}.quick.dino`;

/** Pure: a positive integer version from a meta value, else null. */
export function parseVersion(value) {
    return Number.isInteger(value) && value > 0 ? value : null;
}

/**
 * Pure: decides each built book against the live list. `built` is `[{ id, version }]` (version as read from meta.json,
 * any type), `live` is `[{ id, version }]`. Returns `{ id, version, liveVersion, outcome }` per built book, built order.
 */
export function planStoreUploads(built, live) {
    const liveById = new Map(live.map((item) => [item.id, item.version]));
    return built.map(({ id, version }) => {
        const parsed = parseVersion(version);
        const liveVersion = liveById.get(id) ?? null;
        if (!STORY_ID_PATTERN.test(id ?? '') || parsed === null) return { id, version, liveVersion, outcome: Outcome.Invalid };
        if (liveVersion === null || parsed > liveVersion) return { id, version: parsed, liveVersion, outcome: Outcome.Upload };
        return { id, version: parsed, liveVersion, outcome: parsed === liveVersion ? Outcome.UpToDate : Outcome.LiveNewer };
    });
}

/** Pure: the meta.json upload alone, for a book whose version is already live. */
export function metaUpload({ id }, folder) {
    return { name: META_FILE, key: `${KEY_PREFIX}/${id}/${META_FILE}`, path: join(folder, META_FILE), contentType: 'application/json' };
}

// ---- Slice 806 A1: editions. One `edition-<UTC time>.json` per published state of a book's files, written BEFORE its meta.json, never overwritten, never deleted. ----

export const EDITION_FORMAT = 1;
const EDITION_FILE = /^edition-\d{8}T\d{6}Z\.json$/; // private, like meta.json: never copied to the public bucket
const EDITION_PACK_FIELDS = ['version', 'bytes', 'listenSeconds', 'listenTake', 'Schema-version', 'Compatibility-Schema-Versions'];

/** Pure: `20270101T211330Z` from an ISO time; the name of an edition file sorts by time. */
export function editionStamp(iso) {
    return new Date(iso).toISOString().replace(/[-:]/g, '').replace(/\.\d+Z$/, 'Z');
}

/** Pure: the edition a built meta.json describes (its package version, each sound pack with its reader fields, the preview a paid book needs), or null when meta.json has no usable version. */
export function editionOf(metaText) {
    const meta = JSON.parse(metaText);
    const version = parseVersion(meta.version);
    if (version === null) return null;
    const audio = Object.fromEntries(Object.entries(meta.audio ?? {}).map(([language, pack]) => [language, Object.fromEntries(EDITION_PACK_FIELDS.filter((field) => pack?.[field] !== undefined).map((field) => [field, pack[field]]))]));
    const wanted = previewWanted(meta, version);
    return {
        editionFormat: EDITION_FORMAT, version, formatVersion: meta.schemaVersion ?? 1, bytes: meta.bytes ?? null, hdBytes: meta.hdBytes ?? null, quickBytes: meta.quickBytes ?? null,
        preview: wanted === null ? null : { version, audio: wanted.audio }, audio,
    };
}

/** Pure: the files of two meta.json texts differ (package version, sizes, any sound pack or its reader fields), ignoring titles, credits, prices and the like. An unreadable live text counts as different. */
export function filesDiffer(builtText, liveText) {
    try {
        return JSON.stringify(canonical(editionOf(builtText))) !== JSON.stringify(canonical(editionOf(liveText)));
    } catch {
        return true;
    }
}

/** Pure: the upload of an edition file (path in `folder`), named by the time `now`. */
export function editionUpload({ id }, folder, now) {
    const name = `edition-${editionStamp(now)}.json`;
    return { name, key: `${KEY_PREFIX}/${id}/${name}`, path: join(folder, name), contentType: 'application/json' };
}

/**
 * Writes the edition of the meta.json in `folder` and sends it (the caller sends meta.json right after). It ADDS a file and nothing else: a failure here never stops the publish or
 * delists a book, it is one warning line (the list then follows meta.json as before, and the next publish writes its own edition).
 */
export function putEdition(book, folder, { put, now = () => new Date().toISOString(), warn = console.warn }) {
    try {
        const edition = editionOf(readFileSync(join(folder, META_FILE), 'utf8'));
        if (edition === null) return null;
        const upload = editionUpload(book, folder, now());
        writeFileSync(upload.path, `${JSON.stringify(edition, null, 2)}\n`);
        put(upload);
        return upload.name;
    } catch (error) {
        warn(`::warning::edition of ${book.id} not written (the book is published without it): ${error instanceof Error ? error.message : String(error)}`);
        return null;
    }
}

function canonical(value) {
    if (Array.isArray(value)) return value.map(canonical);
    if (value && typeof value === 'object') return Object.fromEntries(Object.keys(value).sort().map((key) => [key, canonical(value[key])]));
    return value;
}

/** Pure: whether the built meta.json text differs in content (key order and whitespace ignored) from the live one; a missing or unreadable live meta counts as different. */
export function metaDiffers(builtText, liveText) {
    if (liveText === null || liveText === undefined) return true;
    try {
        return JSON.stringify(canonical(JSON.parse(builtText))) !== JSON.stringify(canonical(JSON.parse(liveText)));
    } catch {
        return true;
    }
}

/** Pure: whether the bucket's meta.json text is absent or has exactly the built version (a newer or unreadable one must never be overwritten by an older run). */
export function bucketVersionMatches(liveText, builtVersion) {
    if (liveText === null || liveText === undefined) return true;
    try {
        return JSON.parse(liveText).version === builtVersion;
    } catch {
        return false;
    }
}

/**
 * Re-uploads meta.json alone for each book whose built version equals the live one but whose built meta differs from the
 * bucket's. `liveMeta(upload)` returns the bucket's meta.json text, or null when there is none. A failing book is skipped, the
 * run then throws listing them (the error carries `done`). Returns the ids refreshed.
 */
export function runMetaRefresh(plan, root, { put, liveMeta, packageExists = () => false, audioExists = packageExists, insideExists = () => true, preview = null, editions = false }) {
    const done = [];
    const failures = [];
    for (const book of plan.filter((item) => item.outcome === Outcome.UpToDate)) {
        try {
            putAudioPacks(book, join(root, book.id), { put, packageExists: audioExists }); // Slice 265: a pack built in this run goes up even when the meta is unchanged
            const upload = metaUpload(book, join(root, book.id));
            const live = liveMeta(upload);
            if (!bucketVersionMatches(live, book.version)) {
                console.warn(`warning: ${book.id} bucket meta.json is not v${book.version}; not refreshing it or its pictures`);
                continue;
            }
            const pictureFailure = tryPutMissingInside(book, join(root, book.id), { put, insideExists }); // Slice 693 A3: a failed picture never skips the meta refresh below; it fails the run at the end
            if (pictureFailure) failures.push(`${book.id}: inside pictures: ${pictureFailure}`);
            preview?.(book.id, book.version, join(root, book.id)); // Slice 804 A1: a live book whose preview (or a new pack's preview sound) is missing gets it here, before its meta.json is refreshed; a preview that fails leaves the meta as it is (the pictures above are already in)
            if (!metaDiffers(readFileSync(upload.path, 'utf8'), live)) continue;
            if (editions && filesDiffer(readFileSync(upload.path, 'utf8'), live)) putEdition(book, join(root, book.id), { put }); // Slice 806 A1: a new sound pack or reader field is a new edition; a credit line or title change is not
            put(upload);
            done.push(book.id);
        } catch (error) {
            failures.push(`${book.id}: ${error instanceof Error ? error.message : String(error)}`);
        }
    }
    if (failures.length > 0) throw Object.assign(new Error(`${failures.length} store meta.json refresh(es) failed: ${failures.join('; ')}`), { done });
    return done;
}

/** Slice 693 A3: runs putMissingInside and returns the failure's message, or null when it went through (the caller decides what a failure costs). */
function tryPutMissingInside(book, folder, options) {
    try {
        putMissingInside(book, folder, options);
        return null;
    } catch (error) {
        return error instanceof Error ? error.message : String(error);
    }
}

/** Slice 693 A3: whether an answer to a request for one inside picture means it is in the store: 200 yes, 404 no; any other status is treated as there (never re-upload on a flaky answer) and warned. */
export function insideStatusExists(status, label, warn = console.warn) {
    if (status === 200) return true;
    if (status === 404) return false;
    warn(`warning: ${label} answered ${status}; treating it as present`);
    return true;
}

/** Slice 750 L2: the MD5 hex in a HEAD answer's ETag (quoted, maybe with a W/ prefix), lower case; null when the value is no such hex (a multipart or other ETag says nothing about the bytes). */
export function md5FromEtag(etag) {
    const hex = /^(?:W\/)?"?([0-9a-fA-F]{32})"?$/.exec(String(etag ?? '').trim());
    return hex ? hex[1].toLowerCase() : null;
}

/**
 * Slice 750 L2: whether the live picture is the built one, by the HEAD answer's ETag (the MD5 of the file). `inside/` is not in the content hash
 * (BookHash.cs), so a changed picture goes out again under the same version. No usable ETag, or no built file to compare: the safe side is "same"
 * (never re-send on a doubtful answer), with a warning.
 */
export function insideEtagSame(response, builtPath, label, warn = console.warn) {
    if (!builtPath) return true;
    const live = md5FromEtag(response.headers?.get?.('etag'));
    if (!live) {
        warn(`warning: ${label} has no usable ETag; treating it as unchanged`);
        return true;
    }
    return live === createHash('md5').update(readFileSync(builtPath)).digest('hex');
}

/** Slice 693 A3: asks the live store (HEAD, the Worker answers it from its list; the query only steps past any cache) whether one inside picture is there (and, with `builtPath`, is the built one: Slice 750 L2). A network error counts as present, with a warning. */
export async function insidePictureLive(base, id, name, { fetchFn = fetch, warn = console.warn, builtPath = null } = {}) {
    const url = `${base}/${id}/${name.replace(/\.jpg$/, '')}`;
    try {
        const response = await fetchFn(`${url}?t=${Date.now()}`, { method: 'HEAD', headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
        const exists = insideStatusExists(response.status, url, warn);
        return exists && response.status === 200 ? insideEtagSame(response, builtPath, url, warn) : exists;
    } catch (error) {
        warn(`warning: ${url} could not be asked (${error instanceof Error ? error.message : String(error)}); treating it as present`);
        return true;
    }
}

/**
 * Slice 693 A3: before the uploads, asks the live store (all at once) which inside pictures exist (and are the built ones) for the up-to-date books whose
 * built folder has them. Returns a synchronous `insideExists(upload)`; a picture it never asked about counts as present. Its
 * `error` (Slice 750 L2) is set when any request got neither 200 nor 404 (or no answer), naming each such picture: the run goes on with the rest and fails at its end.
 */
export async function liveInsideChecker(plan, root, base, options = {}) {
    const asked = plan.filter((item) => item.outcome === Outcome.UpToDate)
        .flatMap((item) => insideUploads(item, join(root, item.id), insideFilesIn(join(root, item.id))).map((upload) => ({ upload, id: item.id })));
    const { fetchFn = fetch } = options;
    const refused = [];
    const counting = (label) => async (url, init) => {
        try {
            const response = await fetchFn(url, init);
            if (response.status !== 200 && response.status !== 404) refused.push(`${label} (${response.status})`);
            return response;
        } catch (error) {
            refused.push(`${label} (${error instanceof Error ? error.message : String(error)})`);
            throw error;
        }
    };
    const answers = await Promise.all(asked.map(({ upload, id }) => insidePictureLive(base, id, upload.name, { ...options, fetchFn: counting(`${id}/${upload.name}`), builtPath: upload.path })));
    const known = new Map(asked.map(({ upload }, index) => [upload.key, answers[index]]));
    const exists = (upload) => known.get(upload.key) ?? true;
    exists.error = refused.length > 0
        ? new Error(`the live store answered ${refused.length} of the ${asked.length} inside picture requests with neither 200 nor 404, so those pictures could not be checked: ${refused.sort().join(', ')}`)
        : null;
    return exists;
}

/** Slice 693 A3: sends the inside pictures of one built book that are not in the bucket yet (one that is there is never sent again). Every picture is tried; a failure throws naming each one. Returns the names sent. */
export function putMissingInside(book, folder, { put, insideExists }) {
    const sent = [];
    const failed = [];
    for (const upload of insideUploads(book, folder, insideFilesIn(folder))) {
        if (insideExists(upload)) continue;
        try {
            put(upload);
            sent.push(upload.name);
        } catch (error) {
            failed.push(`${upload.name}: ${error instanceof Error ? error.message : String(error)}`);
        }
    }
    if (failed.length > 0) throw new Error(failed.join(', '));
    return sent;
}

/** The inside pictures (Slice 648 A3): the builder writes inside-1.jpg .. inside-3.jpg beside the cover, all three or none. */
export const INSIDE_FILES = [1, 2, 3].map((n) => `inside-${n}.jpg`);

/** The inside pictures the built folder holds (the builder writes all three or none; a partial set is uploaded as found). */
export function insideFilesIn(folder) {
    return INSIDE_FILES.filter((name) => existsSync(join(folder, name)));
}

/** Pure: the upload records for the inside pictures named, in order. */
export function insideUploads({ id }, folder, names) {
    return names.map((name) => ({ name, key: `${KEY_PREFIX}/${id}/${name}`, path: join(folder, name), contentType: 'image/jpeg' }));
}

/** Pure: the uploads for one book, in the order they must run: cover, inside pictures (Slice 648 A3, only when built), package, high-res package (only when the book has one, Slice 375 B), quick package (only when built, Slice 463), meta.json last. */
export function uploadsFor({ id, version }, folder, hasCover, hasHd = false, hasQuick = false, insideNames = []) {
    const key = (name) => `${KEY_PREFIX}/${id}/${name}`;
    const uploads = [];
    if (hasCover) uploads.push({ name: COVER_FILE, key: key(COVER_FILE), path: join(folder, COVER_FILE), contentType: 'image/jpeg' });
    uploads.push(...insideUploads({ id }, folder, insideNames));
    uploads.push({ name: packageName(version), key: key(packageName(version)), path: join(folder, packageName(version)), contentType: 'application/octet-stream', isPackage: true });
    if (hasHd) uploads.push({ name: hdPackageName(version), key: key(hdPackageName(version)), path: join(folder, hdPackageName(version)), contentType: 'application/octet-stream', isPackage: true, isHdPackage: true });
    if (hasQuick) uploads.push({ name: quickPackageName(version), key: key(quickPackageName(version)), path: join(folder, quickPackageName(version)), contentType: 'application/octet-stream', isPackage: true, isQuickPackage: true });
    uploads.push({ name: META_FILE, key: key(META_FILE), path: join(folder, META_FILE), contentType: 'application/json' });
    return uploads;
}

/**
 * Pure (Slice 265): the audio pack zips a built book folder holds that its meta.json lists (`audio`: language to {version}), as uploads. Only a pack built in this run is in the folder
 * (the build step builds just the languages the live store is behind on), so a listed pack that is not there is already live and is skipped. `fileExists(path)` is injectable.
 */
export function audioUploadsFor({ id }, folder, metaText, fileExists = existsSync) {
    let audio;
    try {
        audio = JSON.parse(metaText).audio;
    } catch {
        return [];
    }
    if (!audio || typeof audio !== 'object') return [];
    const packs = Object.keys(audio).sort().map((language) => `audio-${language}-v${audio[language]?.version}.zip`)
        .filter((name) => AUDIO_PACK_FILE.test(name) && fileExists(join(folder, name)))
        .map((name) => ({ name, key: `${KEY_PREFIX}/${id}/${name}`, path: join(folder, name), contentType: 'application/zip', isAudioPack: true }));
    return [...packs, ...listenUploadsFor({ id }, folder, audio, fileExists)];
}

/** Pure (Slice 771 E3): the listening track's file name; a take adds `-t<k>`, no take is the name from before takes. */
export function listenFileName(language, version, take) {
    return Number(take) > 0 ? `listen-${language}-v${version}-t${Number(take)}.m4a` : `listen-${language}-v${version}.m4a`;
}

/** Pure (Slice 771 E3): two takes are the same when both are absent or both name one number. */
const sameTake = (a, b) => (Number(a) > 0 ? Number(a) : 0) === (Number(b) > 0 ? Number(b) : 0);

/** Pure (Slice 281): the listening tracks (`listen-<lang>-v<n>.m4a`, built by `BookBuilder build-listen`) of the packs meta.json lists with a `listenSeconds`, when built into this folder. They go up with the packs, before meta.json. */
export function listenUploadsFor({ id }, folder, audio, fileExists = existsSync) {
    return Object.keys(audio).sort().filter((language) => Number(audio[language]?.listenSeconds) > 0)
        .map((language) => listenFileName(language, audio[language]?.version, audio[language]?.listenTake))
        .filter((name) => LISTEN_TRACK_FILE.test(name) && fileExists(join(folder, name)))
        .map((name) => ({ name, key: `${KEY_PREFIX}/${id}/${name}`, path: join(folder, name), contentType: 'audio/mp4', isAudioPack: true }));
}

/**
 * Pure (Slice 265): whether the live /api/stories list already offers this audio pack. The Worker lists a pack only when its zip is in the bucket, so the list answers "is it there"
 * without downloading the zip (a `wrangler r2 object get` fetches the whole file). `upload.key` is `dinoreader/stories/<id>/audio-<language>-v<n>.zip`.
 */
export function audioPackIsLive(live, upload) {
    const match = /\/([0-9a-f]{32})\/(audio-.+\.zip)$/.exec(upload.key ?? '');
    const pack = match ? audioPackFileOf(match[2]) : null;
    if (!pack) return false;
    const story = live.find((item) => item.id === match[1]);
    return Number(story?.audio?.[pack.language]?.version) === pack.version;
}

function audioPackFileOf(file) {
    const match = /^audio-(.+)-v(\d+)\.zip$/.exec(file);
    return match ? { language: match[1], version: Number(match[2]) } : null;
}

/**
 * Pure (Slice 281, design 2): whether an audio upload counts as already live. **A listening track is live only when the book's meta.json in the bucket lists its `listenSeconds` at that pack version**
 * (`bucketAudio(id)`: that meta's `audio` object, from the live state read once at the start of the run; the Worker serves nothing else). An unlisted track key is not served, so it may be written
 * (again, over a leftover of a failed run) and meta.json is written last with the length of the file just uploaded; a listed one is never rewritten (Decision 163). A zip is asked of the live list
 * (`audioPackIsLive`: it is large, so it is never downloaded to ask). No bucket request is made here.
 */
export function audioUploadExists(live, upload, bucketAudio) {
    const track = LISTEN_TRACK_KEY_PARTS.exec(upload.key ?? '');
    if (!track) return audioPackIsLive(live, upload);
    const listed = bucketAudio(track[1])?.[track[2]];
    // Slice 771 E3: a track of another take is another file, so a listed take other than this upload's does not make it live: a new take is uploaded.
    return Number(listed?.version) === Number(track[3]) && Number(listed?.listenSeconds) > 0 && sameTake(listed?.listenTake, track[4]);
}

/**
 * Pure (Slice 281): the live list with each pack's `listenSeconds` taken from the book's meta.json in the bucket (`bucketAudio(id)`: its `audio` object, or null), for the books in `ids` only. The Worker's list
 * omits `listenSeconds` until it is deployed, and meta.json is written after the track, so a listed length means the track is there.
 */
export function withBucketListen(live, ids, bucketAudio) {
    const wanted = new Set(ids);
    return live.map((story) => {
        if (!wanted.has(story.id) || !story.audio) return story;
        const fromBucket = bucketAudio(story.id) ?? {};
        const audio = Object.fromEntries(Object.entries(story.audio).map(([language, info]) => {
            const listed = fromBucket[language];
            const same = Number(listed?.version) === Number(info?.version) && Number(listed?.listenSeconds) > 0;
            const take = Number(listed?.listenTake) > 0 ? { listenTake: Number(listed.listenTake) } : {};
            if (!same) return [language, info];
            // The Worker's list carries the length but never the take, so the bucket's take is merged in whether or not the list listed a length.
            return [language, { ...info, listenSeconds: Number(info?.listenSeconds) > 0 ? info.listenSeconds : Number(listed.listenSeconds), ...take }];
        }));
        return { ...story, audio };
    });
}

/**
 * Pure (Slice 265): meta.json text with its `audio` entries limited to packs that are live (`liveAudio`: language to {version}) or whose zip was built into this folder (`fileExists`). A pack whose
 * build or content store fetch failed is dropped, so a listed pack is always in the bucket. Returns `{ text, removed }`; `text` is unchanged when nothing is dropped or the meta is unreadable.
 */
export function pruneUnbuiltAudio(metaText, folder, liveAudio, fileExists = existsSync) {
    let meta;
    try {
        meta = JSON.parse(metaText);
    } catch {
        return { text: metaText, removed: [] };
    }
    if (!meta.audio || typeof meta.audio !== 'object') return { text: metaText, removed: [] };
    const kept = {};
    const removed = [];
    let listenChanged = false;
    for (const [language, info] of Object.entries(meta.audio)) {
        const live = Number(liveAudio?.[language]?.version) >= Number(info?.version); // a higher live version is fine (audioPacksBehind builds nothing then)
        if (!live && !fileExists(join(folder, `audio-${language}-v${info?.version}.zip`))) {
            removed.push(language);
            continue;
        }
        const reconciled = reconcileListen(language, info, liveAudio?.[language], folder, fileExists);
        listenChanged ||= reconciled !== info;
        kept[language] = reconciled;
    }
    if (removed.length === 0 && !listenChanged) return { text: metaText, removed };
    const { audio, ...rest } = meta;
    return { text: `${JSON.stringify(Object.keys(kept).length > 0 ? { ...rest, audio: kept } : rest, null, 2)}\n`, removed };
}

/**
 * Pure (Slice 281): one listed pack with its listening track made consistent with the bucket, so meta.json and the bucket always describe the same bytes. A track the bucket's meta.json already lists at this version
 * (`liveInfo`) keeps that length, whatever the build says (it is never rewritten); else a `listenSeconds` is kept only when the track was built into this folder (it is uploaded before meta.json) and dropped
 * otherwise. `liveInfo` comes from a meta.json read that succeeded (an unreadable bucket stops the run before this), so an absent entry here means "not listed", never "could not tell". Returns `info` itself when nothing changes.
 */
export function reconcileListen(language, info, liveInfo, folder, fileExists = existsSync) {
    // Slice 771 E3: only the live track of the SAME take is kept as it is; a build with a newer take is another file and goes up (its length is the one just built).
    const liveTrack = Number(liveInfo?.version) === Number(info?.version) && Number(liveInfo?.listenSeconds) > 0 && sameTake(liveInfo?.listenTake, info?.listenTake) ? Number(liveInfo.listenSeconds) : null;
    if (liveTrack !== null) return Number(info?.listenSeconds) === liveTrack ? info : { ...info, listenSeconds: liveTrack };
    if (!(Number(info?.listenSeconds) > 0) || fileExists(join(folder, listenFileName(language, info?.version, info?.listenTake)))) return info;
    const { listenSeconds, listenTake, ...without } = info;
    return without;
}

export const BOOK_ACCESS = ['free', 'paid'];
export const BOOK_PRODUCT_PREFIX = 'uk.sirous.dinoreader.book.';

/**
 * Pure (Slice 346): what a book's `book.json` says about selling it: `access` is `free` only when it says so (default paid). `productId` is its own in book.json, else `uk.sirous.dinoreader.book.<stem>`.
 * Only with `storeSafe` (the live switch is on, and store-products.mjs) is every hyphen of the stem turned into `_` (Google Play takes no hyphen); without it the result is exactly what main always produced (check2 #2).
 * Slice 793: only a book on the closed list of books-sold-one-by-one.mjs has a product. Any other book gets its `access` alone (no `productId`, no `priceGroup`), whatever its book.json says: a paid one is opened by Dino Plus only.
 */
export function accessOf(info, stem, { storeSafe = false } = {}) {
    const access = info?.access === 'free' ? 'free' : 'paid';
    if (!isSoldOneByOne(stem)) return { access };
    const own = typeof info?.productId === 'string' && info.productId.trim() !== '' ? info.productId.trim() : null;
    const productId = own ?? `${BOOK_PRODUCT_PREFIX}${storeSafe ? stem.replaceAll('-', '_') : stem}`;
    const priceGroup = typeof info?.priceGroup === 'string' ? info.priceGroup.trim() : '';
    return { access, productId, ...(priceGroup === '' ? {} : { priceGroup }) };
}

/** Pure (Slice 346): meta.json text carrying `access`, `productId` and a book's own `priceGroup` (Slice 647a); a field `fields` lacks is removed from the meta (Slice 793). Returns the text itself when it already has exactly those values, or when it is unreadable. */
export function withAccess(metaText, fields) {
    let meta;
    try {
        meta = JSON.parse(metaText);
    } catch {
        return metaText;
    }
    if (meta.access === fields.access && meta.productId === fields.productId && meta.priceGroup === fields.priceGroup) return metaText;
    return `${JSON.stringify({ ...meta, access: fields.access, productId: fields.productId, priceGroup: fields.priceGroup }, null, 2)}\n`;
}

/** Pure (Slice 346, check8 #10): throws when two paid books map to one product id (stems a-b and a_b both give a_b), as store-products.mjs refuses: one purchase would unlock both. */
export function refuseSharedProductIds(contents) {
    const byProduct = new Map();
    for (const { stem, info } of contents) {
        const { access, productId } = accessOf(info, stem, { storeSafe: true });
        if (access === 'free' || productId === undefined) continue; // Slice 793: a book with no product shares none
        byProduct.set(productId, [...(byProduct.get(productId) ?? []), stem]);
    }
    const shared = [...byProduct].filter(([, stems]) => stems.length > 1);
    if (shared.length === 0) return;
    throw new Error(shared.map(([productId, stems]) => `product id "${productId}" is shared by ${stems.join(', ')} (one purchase would unlock all of them: give one a productId in its book.json)`).join('; '));
}

/**
 * Writes each built book's `access` and `productId` (from its content folder's book.json, found by story id) into its built meta.json; `contentById` maps a story id to `{ stem, info }`. A built book with no content folder is left as it is.
 * `storeSafe` (derived from the live paidBooks switch on every run, check3 #1) is the ONE gate of this slice's new behaviour: only then are product ids underscored and a shared id refused; without it the metas are byte-identical to main's.
 */
export function applyAccessToBuiltMetas(root, built, contentById, { storeSafe = false } = {}) {
    if (storeSafe) refuseSharedProductIds([...contentById.values()]);
    for (const { id } of built) {
        const path = join(root, id, META_FILE);
        const content = contentById.get(id);
        if (!content || !existsSync(path)) continue;
        const text = readFileSync(path, 'utf8');
        const next = withAccess(text, accessOf(content.info, content.stem, { storeSafe }));
        if (next !== text) writeFileSync(path, next);
    }
}

const ISO_DATE_ONLY = /^\d{4}-\d{2}-\d{2}$/;

const ISO_8601_TIME = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d{1,9})?)?(Z|[+-]\d{2}:\d{2})$/;

/** Pure (Slice 470): a valid ISO 8601 timestamp (date, "T", time and a zone) normalised to UTC, else null. */
export function normalisedTime(value) {
    if (typeof value !== 'string' || !ISO_8601_TIME.test(value.trim())) return null;
    const time = new Date(value.trim()).getTime();
    return Number.isNaN(time) ? null : new Date(time).toISOString();
}

/**
 * Pure (Slice 470): the `addedAt` (exact UTC time the book first went live) one book's meta.json must carry. It is written once and never changes on a later version:
 * the live meta's `addedAt` wins; a book that is live without one is backfilled from its date-only `added` (live meta first, else the built one) at 00:00 UTC, and gets none when it has no `added`
 * either (no tool reads the first upload time from R2, so such a book is never "new" in the app); a book that is not live yet gets `now`. `liveEntry` is the book's entry of the live-state file (null when it is not live).
 */
export function resolveAddedAt({ liveEntry, builtAdded, now }) {
    if (!liveEntry || !(liveEntry.version > 0)) return normalisedTime(now);
    const kept = normalisedTime(liveEntry.addedAt);
    if (kept !== null) return kept;
    const date = [liveEntry.added, builtAdded].find((added) => typeof added === 'string' && ISO_DATE_ONLY.test(added.trim()));
    return date === undefined ? null : normalisedTime(`${date.trim()}T00:00:00.000Z`);
}

/** Pure (Slice 470): meta.json text carrying `addedAt`. Returns the text itself when it already has exactly that value, when `addedAt` is null, or when it is unreadable. */
export function withAddedAt(metaText, addedAt) {
    let meta;
    try {
        meta = JSON.parse(metaText);
    } catch {
        return metaText;
    }
    if (addedAt === null || meta.addedAt === addedAt) return metaText;
    return `${JSON.stringify({ ...meta, addedAt }, null, 2)}\n`;
}

/** Pure (Slice 470): `{ addedAt }` and/or `{ added }` of a live meta.json text for the live-state file (each only when valid), else `{}`. */
export function addedEntry(metaText) {
    if (metaText === null || metaText === undefined) return {};
    let meta;
    try {
        meta = JSON.parse(metaText);
    } catch {
        return {};
    }
    const addedAt = normalisedTime(meta?.addedAt);
    const added = typeof meta?.added === 'string' && ISO_DATE_ONLY.test(meta.added.trim()) ? meta.added.trim() : null;
    return { ...(addedAt === null ? {} : { addedAt }), ...(added === null ? {} : { added }) };
}

/** Writes each built book's `addedAt` (see resolveAddedAt) into its built meta.json; `state` is the live-state file's content, `now` the run's ISO time. */
export function applyAddedAtToBuiltMetas(root, built, state, now) {
    for (const { id } of built) {
        const path = join(root, id, META_FILE);
        if (!existsSync(path)) continue;
        const text = readFileSync(path, 'utf8');
        let builtAdded = null;
        try {
            builtAdded = JSON.parse(text).added ?? null;
        } catch {
            continue; // an unreadable meta is reported as invalid by the plan
        }
        const addedAt = resolveAddedAt({ liveEntry: state?.[id] ?? null, builtAdded, now });
        if (addedAt === null) console.warn(`warning: ${id} is live without addedAt or added; it gets no addedAt and is never "new" in the app`);
        const next = withAddedAt(text, addedAt);
        if (next !== text) writeFileSync(path, next);
    }
}

function readContentById() {
    const stems = readdirSync(CONTENT_ROOT, { withFileTypes: true }).filter((entry) => entry.isDirectory() && existsSync(join(CONTENT_ROOT, entry.name, BOOK_FILE))).map((entry) => entry.name);
    const infos = stems.map((stem) => ({ stem, info: JSON.parse(readFileSync(join(CONTENT_ROOT, stem, BOOK_FILE), 'utf8')) }));
    return new Map(infos.map((content) => [String(content.info.id).toLowerCase(), content]));
}

/** Rewrites each built book's meta.json without the audio packs that are neither live nor built here (see pruneUnbuiltAudio); logs each dropped pack. */
function pruneBuiltMetas(root, built, live) {
    for (const { id } of built) {
        const path = join(root, id, META_FILE);
        if (!existsSync(path)) continue;
        const { text, removed } = pruneUnbuiltAudio(readFileSync(path, 'utf8'), join(root, id), live.find((story) => story.id === id)?.audio, existsSync);
        if (removed.length === 0) continue;
        console.warn(`warning: ${id} meta.json lists audio pack(s) ${removed.join(', ')} that are neither live nor built in this run; not listing them`);
        writeFileSync(path, text);
    }
}

/** Warns about audio zips built for a book whose outcome sends nothing (live newer or invalid), so a pack built for nothing is visible. */
function warnUnsentAudio(plan, root) {
    for (const item of plan.filter((entry) => entry.outcome === Outcome.LiveNewer || entry.outcome === Outcome.Invalid)) {
        const folder = join(root, item.id);
        const metaPath = join(folder, META_FILE);
        const zips = existsSync(metaPath) ? audioUploadsFor({ id: item.id }, folder, readFileSync(metaPath, 'utf8')) : [];
        if (zips.length > 0) console.warn(`warning: ${item.id} (${item.outcome}) has built audio pack(s) ${zips.map((zip) => zip.name).join(', ')} that are not uploaded`);
    }
}

/** Sends the audio packs of one built book that are not in the bucket yet (never overwritten: the same version is the same content), before the cover, package and meta.json. Returns the names sent. */
export function putAudioPacks(book, folder, { put, packageExists }) {
    const sent = [];
    for (const upload of audioUploadsFor(book, folder, readFileSync(join(folder, META_FILE), 'utf8'))) {
        if (packageExists(upload)) {
            console.log(`${upload.key} already exists, not overwriting`);
            continue;
        }
        put(upload);
        sent.push(upload.name);
    }
    return sent;
}

/**
 * Pure (Slice 265): the book languages whose audio pack is behind the live store, so the build step must fetch that book's clips from the content store and pack them. `books` is
 * `[{ stem, id, packs: { <language>: version } }]` (the committed `audioPacks` records of each book's audio-cast.json), `live` the /api/stories list with each story's `audio`
 * (only the packs whose zip is in the bucket). A language is behind when the live store lacks its pack or lists a lower version; a live higher version is left alone.
 */
export function audioPacksBehind(books, live, bucketAudio = () => null) {
    const liveById = new Map(live.map((story) => [story.id, story.audio ?? {}]));
    return books.map(({ stem, id, packs, listen, takes }) => {
        const liveAudio = liveById.get(id) ?? {};
        const hasTrack = (language) => listen === undefined || listen.includes(language); // Slice 409: only a track the book commits can be behind
        const languages = Object.keys(packs).sort().filter((language) => packIsBehind(liveAudio[language], packs[language])
            || (hasTrack(language) && trackIsBehind(liveAudio[language], packs[language], () => bucketAudio(id)?.[language], Number(takes?.[language]) || 0)));
        return { stem, languages };
    }).filter((item) => item.languages.length > 0);
}

/**
 * Pure (Slice 409): the `--audio-behind` lines. `<stem> <language>` when the pack is behind (its clips are fetched and zipped), `<stem> <language> track` when only the listening track is behind (the pack is live at
 * that version: no clips are fetched and nothing is re-zipped; the committed track is staged). The track itself is committed (built on the PC by `BookBuilder build-listen`), never built here.
 */
export function audioBehindLines(books, live, bucketAudio = () => null) {
    const liveById = new Map(live.map((story) => [story.id, story.audio ?? {}]));
    const bookOf = new Map(books.map((book) => [book.stem, book]));
    return audioPacksBehind(books, live, bucketAudio).flatMap(({ stem, languages }) => languages.map((language) => {
        const { id, packs } = bookOf.get(stem);
        return packIsBehind((liveById.get(id) ?? {})[language], packs[language]) ? `${stem} ${language}` : `${stem} ${language} ${TRACK_ONLY}`;
    }));
}

function packIsBehind(liveInfo, version) {
    return !(Number(liveInfo?.version) >= version);
}

// Slice 281: behind also means the pack version is live without its listening track. The track is looked for in the book's meta.json in the bucket (`bucketInfo()`, read only when the list shows no length), not in the Worker's list alone.
// Slice 771 E3: a committed take the bucket's meta.json does not list is behind too (the list does not carry the take, so only the bucket's meta answers).
function trackIsBehind(liveInfo, version, bucketInfo, take = 0) {
    if (Number(liveInfo?.version) !== version) return false;
    if (!(take > 0) && Number(liveInfo?.listenSeconds) > 0) return false;
    const listed = bucketInfo();
    return !(Number(listed?.version) === version && Number(listed?.listenSeconds) > 0 && sameTake(listed?.listenTake, take));
}

/** Pure: the live list from the /api/stories body, as `[{ id, version }]`. Throws on a body that is not the list. */
export function liveFromApi(body) {
    if (!body || !Array.isArray(body.stories)) throw new Error('The store list has no "stories" array.');
    // Slice 648 E2: a paid book's preview links ride along when the list has them (the keys stay absent otherwise).
    return body.stories.map((story) => ({
        id: story.id, version: story.version, title: story.title, audio: story.audio ?? null,
        ...(story.access === undefined ? {} : { access: story.access }),
        ...(story.authorNames === undefined ? {} : { authorNames: story.authorNames }), // Slice 776 A1: the writers' names per language, for the publish check
        ...(story.previewUrl === undefined ? {} : { previewUrl: story.previewUrl }),
        ...(story.previewAudio === undefined ? {} : { previewAudio: story.previewAudio }),
    }));
}

// ---- Slice 648 E2, Slice 804 A: the free 2-page preview of a paid book (`preview-v<n>.dino`, `preview-audio-<lang>-v<n>.zip`), built by `BookBuilder build-preview`.
// Slice 804 A1: it is built and uploaded in the book's own step, BEFORE that book's meta.json, so the list never offers a new pack or story version without its preview. No limit of books per run. ----

export const previewPackageName = (version) => `preview-v${version}.dino`;
export const previewAudioName = (language, version) => `preview-audio-${language}-v${version}.zip`;
const PREVIEW_FILE = /^preview(?:-audio-[a-z]{2,3}(?:-[a-z0-9]{2,8})?)?-v\d+\.(?:dino|zip)$/;
const PREVIEW_LANGUAGE =/^[a-z]{2,3}(?:-[a-z0-9]{2,8})?$/;

/**
 * Pure (Slice 804 A1): the preview files a paid book's `meta.json` needs at story version `version`: the package and one sound per language the meta lists at its pack version.
 * Returns `{ package: <name>, audio: { <language>: <pack version> } }`; a free book (anything but `access: "paid"`) needs none (`null`).
 */
export function previewWanted(meta, version) {
    if (meta?.access !== 'paid' || !Number.isInteger(Number(version)) || Number(version) < 1) return null;
    const audio = Object.fromEntries(Object.entries(meta.audio ?? {})
        .filter(([language, pack]) => PREVIEW_LANGUAGE.test(language) && Number.isInteger(Number(pack?.version)) && Number(pack.version) > 0)
        .map(([language, pack]) => [language, Number(pack.version)]));
    return { package: previewPackageName(Number(version)), audio };
}

/** Pure: the wanted files as `[{ name, language|null, packVersion|null }]`, package first, then the languages in order. */
export function previewFilesOf(wanted) {
    return [{ name: wanted.package, language: null, packVersion: null }, ...Object.keys(wanted.audio).sort().map((language) => ({ name: previewAudioName(language, wanted.audio[language]), language, packVersion: wanted.audio[language] }))];
}

/**
 * Slice 808 C: the smallest size a preview PACKAGE can have and still hold its pictures. The package is the story cut to 2 pages, cover and two page pictures, and every live good one is 457,002 to 977,678 bytes
 * (each real picture is a photographic JPEG of well over 100 KB); the broken one (pictures were Git LFS pointer texts of 131 bytes) is 7,788 bytes. 100,000 is more than 4 times under the smallest good one, so no
 * good preview can be below it, and more than 12 times over the broken one. Only the package is judged; a sound zip holds no pictures.
 */
export const PREVIEW_PACKAGE_MIN_BYTES = 100_000;

/** True when the file is a preview package whose size is READ and under the minimum. A size that cannot be read (null, NaN, no `size` function, an error) is never "broken": nothing is rebuilt or removed on a doubt. */
function isBrokenPackage(file, id, size) {
    if (file.language !== null || size === null) return false;
    let bytes = null;
    try {
        bytes = size({ key: previewKeyOf(id, file.name), id, name: file.name, version: Number(/-v(\d+)\./.exec(file.name)?.[1]) });
    } catch {
        // no-fallback: an unreadable size leaves the preview as it is (the next run asks again)
        return false;
    }
    return typeof bytes === 'number' && Number.isFinite(bytes) && bytes >= 0 && bytes < PREVIEW_PACKAGE_MIN_BYTES;
}

const previewKeyOf = (id, name) => `${KEY_PREFIX}/${id}/${name}`;

/**
 * Slice 804 A1: makes sure a paid book's preview files are in the private bucket, in the book's own step and BEFORE its meta.json goes up (the files are named by version, so nothing changes on a phone until meta.json is listed).
 * `exists({ key })` asks the private bucket; `prepare({ id, version, needPackage, audio })` builds the missing files into `folderOf(id)` (it throws when it cannot); `put(upload)` sends one (private only, `isPreview`).
 * Files already in the bucket are neither built nor sent. Throws naming each file (id and file name, no book text) that could not be built or sent, so the caller leaves the book unpublished. Returns the names sent.
 */
export function ensurePreview({ id, version, meta }, { exists, prepare, put, folderOf, fileExists = existsSync, size = null }) {
    const wanted = previewWanted(meta, version);
    if (wanted === null) return [];
    const missing = previewFilesOf(wanted).filter((file) => !exists({ key: previewKeyOf(id, file.name) }) || isBrokenPackage(file, id, size));
    if (missing.length === 0) return [];
    const audio = Object.fromEntries(missing.filter((file) => file.language !== null).map((file) => [file.language, file.packVersion]));
    try {
        prepare({ id, version: Number(version), needPackage: missing.some((file) => file.language === null), audio });
    } catch (error) {
        throw new Error(`${id}: the preview could not be built (${missing.map((file) => file.name).join(', ')}): ${error instanceof Error ? error.message : String(error)}`);
    }
    const folder = folderOf(id);
    const notBuilt = missing.filter(({ name }) => !fileExists(join(folder, name)));
    if (notBuilt.length > 0) throw new Error(`${id}: preview file(s) not built: ${notBuilt.map((file) => file.name).join(', ')}`);
    const sent = [];
    for (const { name } of missing) {
        put({ name, key: previewKeyOf(id, name), path: join(folder, name), contentType: name.endsWith('.zip') ? 'application/zip' : 'application/octet-stream', isPreview: true });
        sent.push(name);
    }
    return sent;
}

/**
 * Slice 804 B1, the publish guard's preview rule: before a paid book's meta.json goes up, its preview package and a preview sound for every language it lists are in the private bucket.
 * `exists({ key })` asks the bucket (every file is asked, also the ones the live list offers). Returns the missing file names as `[{ name, language|null }]` (a free book: none).
 */
export function previewGaps({ id, version, meta }, exists) {
    const wanted = previewWanted(meta, version);
    if (wanted === null) return [];
    return previewFilesOf(wanted).filter(({ name }) => !exists({ key: previewKeyOf(id, name) })).map(({ name, language }) => ({ name, language }));
}

/** Slice 804 B1: throws naming the book and the languages (and the package) whose preview file is not in the bucket, so the book's meta.json is not sent. No book text. */
export function assertPreviewInBucket({ id, version, meta }, exists) {
    const gaps = previewGaps({ id, version, meta }, exists);
    if (gaps.length === 0) return;
    const languages = gaps.filter((gap) => gap.language !== null).map((gap) => gap.language);
    const parts = [...(gaps.some((gap) => gap.language === null) ? ['the preview package'] : []), ...(languages.length > 0 ? [`the preview sound of ${languages.join(', ')}`] : [])];
    throw new Error(`${id}: ${parts.join(' and ')} not in the bucket, so the book is not published (its live version, sound and preview stay).`);
}

/** Pure: the private-bucket keys of a live story's preview files (from its list entry), so a delisting removes them too. */
export function previewKeysOf(story) {
    const key = (name) => `${KEY_PREFIX}/${story.id}/${name}`;
    const version = Number(/[?&]v=(\d+)/.exec(story.previewUrl ?? '')?.[1]);
    const sounds = Object.entries(story.previewAudio ?? {}).filter(([language]) => PREVIEW_LANGUAGE.test(language)).map(([language, pack]) => previewAudioName(language, Number(pack?.version)));
    const keys = [...(Number.isInteger(version) && version > 0 ? [previewPackageName(version)] : []), ...sounds.filter((name) => !name.endsWith('-vNaN.zip'))];
    return keys.map(key);
}

/** Pure: the contentHash in a live meta.json text, or null (no meta, unreadable, or published before the hash existed). */
export function hashFromMeta(metaText) {
    if (metaText === null || metaText === undefined) return null;
    try {
        const hash = JSON.parse(metaText).contentHash;
        return typeof hash === 'string' && hash.length > 0 ? hash : null;
    } catch {
        return null;
    }
}

/** Pure: the `bytes` (positive integer) in a live meta.json text, or null (Slice 260: the size of the package that is live). */
export function bytesFromMeta(metaText) {
    if (metaText === null || metaText === undefined) return null;
    try {
        const bytes = JSON.parse(metaText).bytes;
        return Number.isInteger(bytes) && bytes > 0 ? bytes : null;
    } catch {
        return null;
    }
}

/** Pure: the `hdBytes` (positive integer) in a live meta.json text, or null (Slice 375 B: the size of the high-res package that is live). */
export function hdBytesFromMeta(metaText) {
    if (metaText === null || metaText === undefined) return null;
    try {
        const bytes = JSON.parse(metaText).hdBytes;
        return Number.isInteger(bytes) && bytes > 0 ? bytes : null;
    } catch {
        return null;
    }
}

/** Pure: `{ hdBytes }` for the live state when the live meta lists a high-res package, else `{}`. */
function hdBytesEntry(metaText) {
    const hdBytes = hdBytesFromMeta(metaText);
    return hdBytes === null ? {} : { hdBytes };
}

/** Pure: `{ bytes }` for the live state when the live meta carries one, else `{}` (BookBuilder then lists the size of what it built). */
function bytesEntry(metaText) {
    const bytes = bytesFromMeta(metaText);
    return bytes === null ? {} : { bytes };
}

/**
 * Pure (Slice 281): `{ audio: { <language>: { version, listenSeconds? } } }` for the live meta's `audio` object (`listenSeconds` only when it is a positive number), else `{}`. This is how a run knows which listening
 * tracks are listed (live), from the one meta.json read per story. An unreadable text gives `{}` (the Worker lists nothing from it either).
 */
export function audioEntry(metaText) {
    if (metaText === null || metaText === undefined) return {};
    let audio;
    try {
        audio = JSON.parse(metaText).audio;
    } catch {
        return {};
    }
    if (!audio || typeof audio !== 'object') return {};
    const listed = Object.entries(audio).map(([language, info]) => [language, { version: Number(info?.version), ...(Number(info?.listenSeconds) > 0 ? { listenSeconds: Number(info.listenSeconds) } : {}), ...(Number(info?.listenSeconds) > 0 && Number(info?.listenTake) > 0 ? { listenTake: Number(info.listenTake) } : {}) }]);
    return listed.length > 0 ? { audio: Object.fromEntries(listed) } : {};
}

/** Pure: the highest package version that exists, probing `exists(version)` upward from `from` until `window` versions in a row are absent; 0 when none. */
export function highestPackage(exists, from, window = PROBE_WINDOW) {
    let highest = 0;
    for (let version = from, misses = 0; misses < window; version++) {
        if (exists(version)) {
            highest = version;
            misses = 0;
        } else {
            misses++;
        }
    }
    return highest;
}

/**
 * Pure: `{ <id>: { version, contentHash, maxPackage } }` for the live list plus `extraIds` (store books that are not live: version 0, so a delisted book's old packages are found too).
 * `liveMeta(id)` returns that story's meta.json text or null; `maxPackage(id, from)` the highest story-v<n>.dino in the bucket at or above `from`.
 */
export function liveStateOf(live, liveMeta, maxPackage = () => 0, extraIds = []) {
    const entries = live.map(({ id, version }) => {
        const metaText = liveMeta(id); // one read per story; an error from it propagates (never read as "no meta")
        return [id, { version, contentHash: hashFromMeta(metaText), maxPackage: maxPackage(id, version + 1), ...bytesEntry(metaText), ...hdBytesEntry(metaText), ...audioEntry(metaText), ...addedEntry(metaText) }];
    });
    const liveIds = new Set(live.map((story) => story.id));
    const extra = extraIds.filter((id) => !liveIds.has(id)).map((id) => [id, { version: 0, contentHash: null, maxPackage: maxPackage(id, 1) }]);
    return Object.fromEntries([...entries, ...extra]);
}

/** Pure: each content folder as `{ stem, id, kind }` (kind lower-cased) from `readBook(stem)`'s parsed book.json. */
export function contentBooks(stems, readBook) {
    return stems.map((stem) => {
        const info = readBook(stem);
        return { stem, id: info.id, kind: String(info.kind ?? '').toLowerCase() };
    });
}

export function readContentBooks() {
    const stems = readdirSync(CONTENT_ROOT, { withFileTypes: true }).filter((entry) => entry.isDirectory() && existsSync(join(CONTENT_ROOT, entry.name, BOOK_FILE))).map((entry) => entry.name);
    return contentBooks(stems, (stem) => JSON.parse(readFileSync(join(CONTENT_ROOT, stem, BOOK_FILE), 'utf8')));
}

/**
 * Pure: the live stories this pipeline manages whose content folder is gone: no built folder, no content folder of that id (`contentIds`: a book that is only invalid
 * has a folder and is not delisted) and `isManaged(id)` (its live meta.json carries a contentHash; a hand-uploaded or older story has none and is left alone).
 */
export function planDeletions(built, live, { contentIds = new Set(), isManaged = () => true } = {}) {
    const builtIds = new Set(built.map((book) => book.id));
    return live.filter((story) => STORY_ID_PATTERN.test(story.id ?? '') && !builtIds.has(story.id) && !contentIds.has(story.id) && isManaged(story.id));
}

/** Pure: throws when a run would delist too many stories at once (more than MAX_DELETIONS, or half of the live list). */
export function checkDeletionLimit(deletions, live) {
    if (deletions.length > MAX_DELETIONS || (deletions.length > 0 && deletions.length * 2 > live.length)) {
        throw new Error(`Refusing to delist ${deletions.length} of ${live.length} live stories (${deletions.map((d) => d.id).join(', ')}): the build probably saw too few content folders. Nothing was delisted.`);
    }
}

/** Pure: the one object a delisting removes: meta.json (the Worker lists a folder only with it); the packages stay for installed copies. */
export function delistKey(id) {
    return `${KEY_PREFIX}/${id}/${META_FILE}`;
}

/**
 * Pure (Slice 806 B2): the live meta.json text with `withdrawn` set (and the UTC time it was set). A withdrawn book is not offered anywhere: the Worker answers 404 for it and the public files host
 * closes it (worker/stories.ts `isWithdrawnMeta`, worker/files-gate.ts), while every file stays in the store. Throws on a text that is not a JSON object, so nothing is ever written blind.
 */
export function withdrawnMetaText(metaText, now = new Date()) {
    const meta = JSON.parse(metaText);
    if (meta === null || typeof meta !== 'object' || Array.isArray(meta)) throw new Error('the live meta.json is not a JSON object, so the book was not withdrawn');
    return `${JSON.stringify({ ...meta, withdrawn: true, withdrawnAt: now.toISOString() }, null, 2)}\n`;
}

/** Logs the plan first (the dry-run line of each id), then withdraws each with `withdraw(id)` (its meta.json is rewritten with `withdrawn`; nothing is deleted). A failure is reported after the others ran. Returns the ids withdrawn. */
export function runDeletions(deletions, { withdraw }) {
    deletions.forEach((story) => console.log(`withdraw: ${story.id} (${story.title ?? 'untitled'}, live v${story.version}) has no content folder; marking its meta.json withdrawn, keeping every file`));
    const done = [];
    const failures = [];
    for (const story of deletions) {
        try {
            withdraw(story.id); // a failure leaves the book listed and the next run plans the withdrawal again
            done.push(story.id);
        } catch (error) {
            failures.push(`${story.id}: ${error instanceof Error ? error.message : String(error)}`);
        }
    }
    if (failures.length > 0) throw Object.assign(new Error(`${failures.length} withdrawal(s) failed: ${failures.join('; ')}`), { done });
    return done;
}

function isStoryFolder(name) {
    if (STORY_ID_PATTERN.test(name)) return true;
    console.warn(`warning: ignoring ${name} in the built store folder; it is not a story id`);
    return false;
}

/** Reads every `<root>/<id>/meta.json` as `[{ id, version }]`; a folder whose name is not a story id is ignored with a warning; a folder with unreadable meta gets version null (reported as invalid). */
export function readBuilt(root) {
    const books = listBuilt(root);
    if (books.length === 0) throw new Error(`No built store books found in ${root}; the build step (dotnet run --project tools/dino/DinoReader.BookBuilder -- build) produced nothing, so nothing was published.`);
    return books;
}

function listBuilt(root) {
    if (!existsSync(root)) return [];
    return readdirSync(root, { withFileTypes: true }).filter((entry) => entry.isDirectory() && isStoryFolder(entry.name)).map((entry) => {
        try {
            const meta = JSON.parse(readFileSync(join(root, entry.name, META_FILE), 'utf8'));
            return { id: entry.name, version: meta.version };
        } catch {
            return { id: entry.name, version: null };
        }
    });
}

/**
 * Runs the upload plan. `put(upload)` sends one file; `packageExists(upload)` says whether that package key is already
 * in the bucket (it is then not sent again). A failing book is skipped and the others still go up; the run then throws once listing every failed book
 * (the error carries `done`). A book without its meta stays unlisted. Returns the ids and versions uploaded.
 */
export function runUploads(plan, root, { put, packageExists, audioExists = packageExists, hasCover = (folder) => existsSync(join(folder, COVER_FILE)), packageSize = null, now = () => new Date().toISOString(), preview = null, editions = false }) {
    const done = [];
    const failures = [];
    for (const book of plan.filter((item) => item.outcome === Outcome.Upload)) {
        try {
            done.push({ id: book.id, version: uploadBook(book, root, { put, packageExists, audioExists, hasCover, packageSize, now, preview, editions }) });
        } catch (error) {
            failures.push(`${book.id}: ${error instanceof Error ? error.message : String(error)}`);
        }
    }
    if (failures.length > 0) throw Object.assign(new Error(`${failures.length} store book(s) failed to upload: ${failures.join('; ')}`), { done });
    return done;
}

/** Moves a built folder to another version: the package (and the high-res one when built) is renamed and meta.json gets the new version. */
function moveToVersion(folder, from, to) {
    renameSync(join(folder, packageName(from)), join(folder, packageName(to)));
    if (existsSync(join(folder, hdPackageName(from)))) renameSync(join(folder, hdPackageName(from)), join(folder, hdPackageName(to)));
    if (existsSync(join(folder, quickPackageName(from)))) renameSync(join(folder, quickPackageName(from)), join(folder, quickPackageName(to)));
    const metaPath = join(folder, META_FILE);
    writeFileSync(metaPath, `${JSON.stringify({ ...JSON.parse(readFileSync(metaPath, 'utf8')), version: to }, null, 2)}\n`);
}

/**
 * Right before the upload: the version this book goes up as. A hashed (pipeline-managed) book never reuses a package version: while `story-v<n>.dino` exists in the bucket the built
 * folder moves to n+1 (at most MAX_VERSION_BUMPS, then it throws). A book without a hash (a starter, versioned by its stamp) keeps its version, and an existing package is then not sent again.
 * Returns `{ version, packageThere }`.
 */
function settleVersion(book, folder, packageExists) {
    const managed = hashFromMeta(readFileSync(join(folder, META_FILE), 'utf8')) !== null;
    let version = book.version;
    for (let bumps = 0; ; bumps++) {
        if (!packageExists({ key: `${KEY_PREFIX}/${book.id}/${packageName(version)}` })) return { version, packageThere: false };
        if (!managed) return { version, packageThere: true };
        if (bumps >= MAX_VERSION_BUMPS) throw new Error(`${book.id}: ${MAX_VERSION_BUMPS} package versions above v${book.version} already exist in the bucket; nothing was uploaded.`);
        console.log(`${packageName(version)} of ${book.id} already exists; building as v${version + 1}`);
        moveToVersion(folder, version, version + 1);
        version++;
    }
}

/** Slice 470 review #2: a book that is not live yet is stamped with the moment its meta.json goes up (the moment it goes live), not the time the run started before the big uploads. */
function stampGoLive(folder, now) {
    const metaPath = join(folder, META_FILE);
    const text = readFileSync(metaPath, 'utf8');
    const next = withAddedAt(text, normalisedTime(now()));
    if (next !== text) writeFileSync(metaPath, next);
}

function uploadBook(book, root, { put, packageExists, audioExists = packageExists, hasCover, packageSize = null, now = () => new Date().toISOString(), preview = null, editions = false }) {
    const folder = join(root, book.id);
    if (!existsSync(join(folder, packageName(book.version)))) throw new Error(`${book.id}: meta.json says v${book.version} but ${packageName(book.version)} is missing.`);
    putAudioPacks(book, folder, { put, packageExists: audioExists }); // Slice 265: the packs go up before the cover, package and meta.json (meta last, so a listed pack is always there)
    const { version, packageThere } = settleVersion(book, folder, packageExists);
    preview?.(book.id, version, folder); // Slice 804 A1: a paid book's preview (package at the settled version, a sound per listed pack) is in the private bucket before anything that lists the new version; a failure leaves the book unpublished
    const hasHd = existsSync(join(folder, hdPackageName(version)));
    const hasQuick = existsSync(join(folder, quickPackageName(version)));
    for (const upload of uploadsFor({ id: book.id, version }, folder, hasCover(folder), hasHd, hasQuick, insideFilesIn(folder))) {
        // Never overwrite a package key: the standard one is known to exist from settleVersion, the high-res and quick ones are asked of the bucket here.
        const asked = upload.isHdPackage || upload.isQuickPackage;
        if (upload.isPackage && (asked ? packageExists({ key: upload.key }) : packageThere)) {
            console.log(`${upload.key} already exists, not overwriting`);
            if (upload.isHdPackage) listBucketSize(folder, upload, packageSize, 'hdBytes');
            if (upload.isQuickPackage) listBucketSize(folder, upload, packageSize, 'quickBytes');
            continue;
        }
        if (editions && upload.name === META_FILE) putEdition(book, folder, { put, now }); // Slice 806 A1: the edition goes up before the meta.json that lists it
        if (upload.name === META_FILE && book.liveVersion === null) stampGoLive(folder, now);
        put(upload);
    }
    return version;
}

/**
 * Review #7: A high-res package already in the bucket is kept, so meta.json must list ITS size, not that of this run's rebuild (a zip is not byte-reproducible). `packageSize(upload)` is the
 * bucket object's size in bytes (null when unknown, then meta.json is left as built). Slice 463: the quick package is kept the same way (`metaKey` is `quickBytes`).
 */
function listBucketSize(folder, upload, packageSize, metaKey) {
    const bytes = packageSize ? packageSize(upload) : null;
    if (!Number.isInteger(bytes) || bytes <= 0) return;
    const metaPath = join(folder, META_FILE);
    const meta = JSON.parse(readFileSync(metaPath, 'utf8'));
    if (meta[metaKey] === bytes) return;
    writeFileSync(metaPath, `${JSON.stringify({ ...meta, [metaKey]: bytes }, null, 2)}
`);
}

/** Pure: the step-summary markdown. */
export function summaryText(plan, uploaded, metaRefreshed = [], delisted = []) {
    const lines = ['### Dino store books'];
    const count = (outcome) => plan.filter((item) => item.outcome === outcome).length;
    lines.push(`${plan.length} built: ${uploaded.length} uploaded, ${count(Outcome.UpToDate)} up to date, ${count(Outcome.LiveNewer)} live newer (skipped), ${count(Outcome.Invalid)} invalid.`);
    uploaded.forEach((book) => lines.push(`- uploaded ${book.id} v${book.version}`));
    metaRefreshed.forEach((id) => lines.push(`- refreshed meta.json of ${id} (same version, changed listing data)`));
    delisted.forEach((id) => lines.push(`- delisted ${id} (content folder deleted; packages kept)`));
    plan.filter((item) => item.outcome === Outcome.LiveNewer).forEach((item) => lines.push(`- warning: ${item.id} built v${item.version} but live is v${item.liveVersion}; not uploaded`));
    plan.filter((item) => item.outcome === Outcome.Invalid).forEach((item) => lines.push(`- error: ${item.id} has no valid version in meta.json`));
    plan.filter((item) => item.outcome === Outcome.AudioGap).forEach((item) => lines.push(`- error: ${item.id} not uploaded: its audio is incomplete, or its id has no complete verdict (see the check-audio step)`));
    plan.filter((item) => item.outcome === Outcome.NoAuthorNames).forEach((item) => lines.push(`- error: ${unnamedWritersMessage(item.id, item.unnamed)}`));
    return lines.join('\n');
}

/** Pure: built books still behind the live list (not live, or a lower version), plus invalid ones. */
export function stillBehind(built, live) {
    return planStoreUploads(built, live).filter((item) => item.outcome === Outcome.Upload || item.outcome === Outcome.Invalid);
}

/** The store's base address (the list's address, which the inside pictures sit under). */
export function storeBaseOf(env) {
    return (env.STORE_API_URL || STORE_API_URL).replace(/\/+$/, '');
}

async function fetchLiveBody(args, env) {
    const fileFlag = args.indexOf('--live-file');
    if (fileFlag !== -1) return JSON.parse(readFileSync(args[fileFlag + 1], 'utf8'));
    const url = `${env.STORE_API_URL || STORE_API_URL}?schema=latest&t=${Date.now()}`; // Slice 806 A3: the publisher compares with the newest books, not with what an older app is given
    const response = await fetch(url, { headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
    if (!response.ok) throw new Error(`GET ${url} answered ${response.status}.`);
    return response.json();
}

async function fetchLive(args, env) {
    return liveFromApi(await fetchLiveBody(args, env));
}

/**
 * Slice 346 (check3 #1/#2): whether the paid-books switch is on, read from the live remote config the app reads (`paidBooks.enabled === true` exactly, the Worker's own rule);
 * anything else in a readable config is off. Derived on every run so a normal run keeps the store ids the switch-on republish wrote.
 * An unreadable config (request failed, not 200, not a JSON object) is NOT off: after APP_CONFIG_ATTEMPTS tries it throws, so the run fails instead of publishing hyphen ids while the switch is on.
 */
export async function paidSwitchOn(env, fetchFn = fetch, wait = sleep) {
    const url = `${env.APP_CONFIG_URL || APP_CONFIG_URL}?t=${Date.now()}`;
    let lastError;
    for (let attempt = 1; attempt <= APP_CONFIG_ATTEMPTS; attempt++) {
        try {
            return await readPaidSwitch(url, fetchFn);
        } catch (error) {
            lastError = error;
            if (attempt < APP_CONFIG_ATTEMPTS) await wait(APP_CONFIG_WAIT_MS);
        }
    }
    throw new Error(`The remote config ${url} could not be read after ${APP_CONFIG_ATTEMPTS} tries (${lastError.message}), so it is unknown whether paid books are on: the run stops rather than publish product ids that could break purchases.`);
}

async function readPaidSwitch(url, fetchFn) {
    const response = await fetchFn(url, { headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
    if (!response.ok) throw new Error(`answered ${response.status}`);
    const config = await response.json();
    if (config === null || typeof config !== 'object' || Array.isArray(config)) throw new Error('not a JSON object');
    return config.paidBooks?.enabled === true;
}

/** The one value every step that builds or compares metas uses: the live switch, or `--force-paid-switch-on` (a local dry run only, never in the workflow, can only force it ON). */
export async function storeSafeOf(args, env, fetchFn = fetch, wait = sleep) {
    return args.includes('--force-paid-switch-on') || await paidSwitchOn(env, fetchFn, wait);
}

// ---- Slice 570: free books also live in the public bucket `dino-free-files` (custom domain files.elinsoft.co.uk), which the Worker reads through the CDN ----

export const FREE_BUCKET_NAME = 'dino-free-files';
export const FREE_FILES_HOST = 'files.elinsoft.co.uk';
export const FREE_FILES_ZONE = 'elinsoft.co.uk';
const CLOUDFLARE_API = 'https://api.cloudflare.com/client/v4';
const PURGE_BATCH = 30;
const LIST_PAGE = 1000;
const HTTP_NOT_FOUND = 404;

/** Pure: `free` or `paid` from a meta.json text, as the Worker's parseAccess (worker/stories.ts): free only when `access` is absent, null or exactly `free`; any other value is paid. Null when it cannot be read. */
export function accessOfMeta(metaText) {
    try {
        const meta = JSON.parse(metaText);
        if (meta === null || typeof meta !== 'object' || Array.isArray(meta)) return null;
        return meta.access === undefined || meta.access === null || meta.access === 'free' ? 'free' : 'paid';
    } catch {
        return null;
    }
}

/** Pure: whether an upload is a file the public bucket holds: the package, quick, high-res, audio packs and the cover; never meta.json and never a listening track (Sonos and Alexa read those from the private bucket). */
export function isPublicCopy(upload) {
    return upload.name !== META_FILE && !EDITION_FILE.test(upload.name) && !LISTEN_TRACK_FILE.test(upload.name) && !PREVIEW_FILE.test(upload.name); // Slice 648 E2: a preview is only ever in the private bucket
}

/** The wrangler arguments for the copy of one upload in the public bucket (after `wrangler`). */
export function freeWranglerArgs(upload) {
    return ['r2', 'object', 'put', `${FREE_BUCKET_NAME}/${upload.key}`, '--file', upload.path, '--remote', '--content-type', upload.contentType];
}

/** Pure: the story id of an object key under `dinoreader/stories/<id>/`, else null. */
export function storyIdOfKey(key) {
    return new RegExp(`^${KEY_PREFIX}/([0-9a-f]{32})/`).exec(key)?.[1] ?? null;
}

/**
 * Pure wrapper: `put(upload)` as before, plus the public copy. A FREE book's file goes to the public bucket right after its private put (so before meta.json, which is always last);
 * a failed copy is a warning only (the Worker falls back to the private bucket for a file the public one lacks). A PAID book copies nothing; its public files are deleted by `deletePaidPublicFiles`
 * BEFORE any upload of the run (so before its paid meta.json goes up). `readMeta(upload)` is the book's built meta.json text.
 */
export function withPublicCopy(put, { putFree, readMeta, warn = console.warn }) {
    return (upload) => {
        const access = accessOfMeta(readMeta(upload));
        put(upload);
        if (access !== 'free' || !isPublicCopy(upload)) return;
        try {
            putFree(upload);
        } catch (error) {
            warn(`::warning::public copy of ${upload.key} failed (${error instanceof Error ? error.message : String(error)}); the Worker serves it from the private bucket until it is copied`);
        }
    };
}

/** Pure: the next list cursor of an R2 object-list answer, or null on the last page. */
export function nextCursorOf(body) {
    const cursor = body?.result_info?.cursor;
    return typeof cursor === 'string' && cursor !== '' ? cursor : null;
}

/**
 * The public bucket through the Cloudflare API (wrangler cannot list a bucket): `list(prefix)` -> keys (any non-2xx answer, a 404 too, throws), `remove(key)`,
 * `purge(keys)` (the CDN keeps a file for 30 days, so a deleted file is purged by URL; the zone is looked up by name; a failure throws). `fetchFn` is injectable.
 */
export function freeBucketApi(env, fetchFn = fetch) {
    if (!env.CLOUDFLARE_API_TOKEN || !env.CLOUDFLARE_ACCOUNT_ID) throw new Error('CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are both needed to list and delete the public files.');
    const headers = { Authorization: `Bearer ${env.CLOUDFLARE_API_TOKEN}`, 'Content-Type': 'application/json' };
    // The CDN purge needs Zone Read and Cache Purge on the free-files zone, which the upload token lacks: CI passes a separate CLOUDFLARE_PURGE_TOKEN for it.
    const purgeHeaders = env.CLOUDFLARE_PURGE_TOKEN ? { ...headers, Authorization: `Bearer ${env.CLOUDFLARE_PURGE_TOKEN}` } : headers;
    const bucket = `${CLOUDFLARE_API}/accounts/${env.CLOUDFLARE_ACCOUNT_ID}/r2/buckets/${FREE_BUCKET_NAME}/objects`;
    const call = async (url, init = {}, callHeaders = headers) => {
        const response = await fetchFn(url, { headers: callHeaders, ...init });
        return { status: response.status, ok: response.ok, body: await response.json().catch(() => null) };
    };
    return {
        async list(prefix) {
            const keys = [];
            let cursor = null;
            do {
                const query = `prefix=${encodeURIComponent(prefix)}&per_page=${LIST_PAGE}${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ''}`;
                const answer = await call(`${bucket}?${query}`);
                if (!answer.ok) throw new Error(`listing ${FREE_BUCKET_NAME} answered ${answer.status}`);
                keys.push(...(answer.body?.result ?? []).map((object) => object.key));
                cursor = nextCursorOf(answer.body);
            } while (cursor !== null);
            return keys;
        },
        async remove(key) {
            const answer = await call(`${bucket}/${encodeURIComponent(key)}`, { method: 'DELETE' });
            if (!answer.ok && answer.status !== HTTP_NOT_FOUND) throw new Error(`deleting ${key} from ${FREE_BUCKET_NAME} answered ${answer.status}`);
        },
        async purge(keys) {
            const zone = await call(`${CLOUDFLARE_API}/zones?name=${FREE_FILES_ZONE}`, {}, purgeHeaders);
            const zoneId = zone.body?.result?.[0]?.id;
            if (!zone.ok || !zoneId) throw new Error(`zone ${FREE_FILES_ZONE} not found (${zone.status})`);
            for (let start = 0; start < keys.length; start += PURGE_BATCH) {
                const files = keys.slice(start, start + PURGE_BATCH).map((key) => `https://${FREE_FILES_HOST}/${key}`);
                const answer = await call(`${CLOUDFLARE_API}/zones/${zoneId}/purge_cache`, { method: 'POST', body: JSON.stringify({ files }) }, purgeHeaders);
                if (!answer.ok) throw new Error(`purging answered ${answer.status}`);
            }
        },
    };
}

/** The same API, built on first use: a run with no paid or delisted book never needs CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID for it. */
export function lazyFreeBucketApi(env, fetchFn = fetch) {
    let api = null;
    const real = () => (api ??= freeBucketApi(env, fetchFn));
    return { list: async (prefix) => real().list(prefix), remove: async (key) => real().remove(key), purge: async (keys) => real().purge(keys) };
}

/**
 * Pure (Slice 570): the public keys a book can have had, from what is known without a list: the cover, the current and the one-behind package, high-res and quick package (the backfill copies
 * those two versions) and every audio pack zip. `state` is `{ version, audio }` (a meta.json or a live list entry); an unknown or malformed field adds nothing. These are purged on every cleanup
 * even when the list is empty, so a purge that failed in an earlier run (after its delete succeeded) is redone.
 */
export function knownPublicKeys(id, { version = null, audio = null } = {}) {
    const key = (name) => `${KEY_PREFIX}/${id}/${name}`;
    const number = Number(version);
    const keys = Number.isInteger(number) && number > 0 ? [number, number - 1].filter((v) => v > 0).flatMap((v) => [packageName(v), hdPackageName(v), quickPackageName(v)]) : [];
    const packs = audio !== null && typeof audio === 'object' && !Array.isArray(audio)
        ? Object.entries(audio).map(([language, record]) => `audio-${language}-v${record?.version}.zip`).filter((name) => AUDIO_PACK_FILE.test(name))
        : [];
    return [COVER_FILE, ...keys, ...packs].map(key);
}

/** Pure: `{ version, audio }` of a meta.json text, or `{}` when it cannot be read. */
export function knownStateOfMeta(metaText) {
    try {
        const meta = JSON.parse(metaText);
        return { version: meta?.version ?? null, audio: meta?.audio ?? null };
    } catch {
        return {};
    }
}

/**
 * Deletes every public file of one book, then ALWAYS purges the CDN copies of every key it deleted plus `knownKeys` (even when the list was empty: a purge that failed last run left its files
 * deleted and still cached). Returns the keys deleted. Nothing here is best effort: a failed list (a 404 too, the bucket must exist), a failed delete or a failed purge throws. When a delete fails
 * midway, the purge still runs (for what was deleted and the known keys) and the delete error is then thrown.
 */
export async function deletePublicBook(id, api, knownKeys = []) {
    if (id === null) return [];
    const keys = await api.list(`${KEY_PREFIX}/${id}/`);
    const deleted = [];
    let failure = null;
    for (const key of keys) {
        try {
            await api.remove(key);
            deleted.push(key);
        } catch (error) {
            failure = error;
            break;
        }
    }
    if (deleted.length > 0) console.log(`removed ${deleted.length} file(s) of ${id} from ${FREE_BUCKET_NAME}`);
    const toPurge = [...new Set([...deleted, ...knownKeys])];
    if (toPurge.length > 0) await api.purge(toPurge);
    if (failure !== null) throw failure;
    return deleted;
}

/**
 * Slice 570: runs before any upload. Every paid book (`knownOf(id)` gives its known keys) has its public files deleted and its CDN copies purged first, on every run (an empty list is cheap,
 * the purge is redone), so the paid meta.json never goes up while a public copy exists and a failed cleanup is retried by the next run. Returns `{ blocked, errors }`: the ids whose cleanup failed
 * (their uploads are dropped from the run) and the errors.
 */
export async function deletePaidPublicFiles(ids, api, consequence = 'nothing of it was published', knownOf = () => []) {
    const blocked = new Set();
    const errors = [];
    for (const id of ids) {
        try {
            await deletePublicBook(id, api, knownOf(id));
        } catch (error) {
            blocked.add(id);
            errors.push(new Error(`public files of ${id} could not be deleted or purged, so ${consequence}: ${error.message}`));
        }
    }
    return { blocked, errors };
}

/**
 * Slice 570: a delisted book's public files are deleted and purged BEFORE its meta.json is removed. A failure keeps that book out of `removable` (it stays live, and the next run plans the
 * delisting again), so the files can never be left behind with the book gone from the live list. Returns `{ removable, errors }`.
 */
export async function deleteBeforeDelisting(deletions, api) {
    const known = (id) => knownPublicKeys(id, deletions.find((story) => story.id === id));
    const { blocked, errors } = await deletePaidPublicFiles(deletions.map((story) => story.id), api, 'it was not delisted (retried next run)', known);
    return { removable: deletions.filter((story) => !blocked.has(story.id)), errors };
}

/**
 * Slice 570: every book whose public files must be cleaned this run, as `{ targets, blocked, errors }`; `targets` maps the id to the keys known for it (purged even when the list is empty).
 * A target is (a) a folder of the built store folder (built or not, whatever its outcome) whose meta.json says paid, and (b) a store book or starter of the content folders that book.json makes paid and
 * that has no built folder this run (a book not rebuilt, or whose built folder is gone), so a free book turned paid is never missed. A folder whose meta.json cannot be read or parsed never
 * aborts the run: it is warned about and skipped (book.json still decides for it), unless that book is being published (`publishing`): its access is unknown, so it is blocked (its uploads
 * are dropped) and an error is returned.
 */
export function planPaidCleanup(root, built, { publishing = new Set(), warn = console.warn, contentById = new Map(), live = [] } = {}) {
    const targets = new Map();
    const blocked = new Set();
    const errors = [];
    const liveKeys = (id) => knownPublicKeys(id, live.find((story) => story.id === id));
    const paidByContent = (id) => { const content = contentById.get(id); return content !== undefined && CLEANED_KINDS.includes(String(content.info?.kind ?? '').toLowerCase()) && accessOf(content.info, content.stem).access === 'paid'; };
    for (const { id } of built) {
        const result = metaAccessOf(root, id);
        if (result.access === null && publishing.has(id)) {
            blocked.add(id);
            errors.push(new Error(`${id}: meta.json could not be read (${result.reason}), so its access is unknown and nothing of it was published`));
        } else if (result.access === null) {
            warn(`::warning::${id}: meta.json could not be read (${result.reason}); its public files are cleaned only if book.json says paid`);
        }
        if (result.access === 'paid' || (result.access === null && paidByContent(id))) targets.set(id, [...knownPublicKeys(id, result.state), ...liveKeys(id)]);
    }
    const builtIds = new Set(built.map((book) => book.id));
    for (const id of contentById.keys()) {
        if (STORY_ID_PATTERN.test(id) && !builtIds.has(id) && paidByContent(id)) targets.set(id, liveKeys(id));
    }
    return { targets, blocked, errors };
}

/** `{ access, state, reason }` of one built folder's meta.json: `access` is `paid`, `free` or null (unreadable or not a JSON object). Never throws. */
function metaAccessOf(root, id) {
    try {
        const text = readFileSync(join(root, id, META_FILE), 'utf8');
        const access = accessOfMeta(text);
        return access === null ? { access, state: {}, reason: 'not a JSON object' } : { access, state: knownStateOfMeta(text), reason: '' };
    } catch (error) {
        return { access: null, state: {}, reason: error instanceof Error ? error.message : String(error) };
    }
}

function runWrangler(args, capture) {
    const { command, args: commandArgs } = wranglerCommand(args);
    return spawnSync(command, commandArgs, capture ? { encoding: 'utf8', env: process.env, maxBuffer: 1024 * 1024 } : { stdio: 'inherit', env: process.env });
}

/** Slice 747: wrangler does not retry an R2 put itself (4.177.0), so one Cloudflare 502 failed a whole book. Each put gets this many tries. */
export const PUT_TRIES = 3;
/** The wait before try n+1, in seconds: it grows with each failed try. */
export const PUT_WAIT_SECONDS = [5, 15];

function sleepSeconds(seconds) {
    Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, seconds * 1000);
}

/**
 * Slice 747: runs `attempt` (it throws on a failed put) up to `tries` times, waiting between tries, and logs one line per retry.
 * After the last try the last error is thrown as it is. Synchronous: the runner and the wait are passed in so a test never sleeps or starts wrangler.
 */
export function putWithRetries(key, attempt, { tries = PUT_TRIES, waits = PUT_WAIT_SECONDS, wait = sleepSeconds, log = console.log } = {}) {
    for (let tryNumber = 1; ; tryNumber++) {
        try {
            return attempt();
        } catch (error) {
            if (tryNumber >= tries) throw error;
            const seconds = waits[Math.min(tryNumber - 1, waits.length - 1)];
            log(`Upload of ${key} failed on try ${tryNumber} of ${tries} (${error instanceof Error ? error.message : String(error)}); trying again in ${seconds} s.`);
            wait(seconds);
        }
    }
}

function putToBucket(upload) {
    console.log(`Uploading ${upload.path} -> ${BUCKET_NAME}/${upload.key}`);
    putWithRetries(upload.key, () => {
        const result = runWrangler(wranglerArgs(upload));
        if (result.error) throw result.error;
        if (result.status !== 0) throw new Error(`wrangler upload of ${upload.key} exited with status ${result.status}.`);
    });
}

function putToFreeBucket(upload) {
    console.log(`Copying ${upload.path} -> ${FREE_BUCKET_NAME}/${upload.key}`);
    putWithRetries(upload.key, () => {
        const result = runWrangler(freeWranglerArgs(upload));
        if (result.error) throw result.error;
        if (result.status !== 0) throw new Error(`wrangler copy of ${upload.key} exited with status ${result.status}.`);
    });
}

/** Slice 570: the book folder's meta.json is read from disk each time (a meta rewritten by a version bump or by the access step is what counts). */
export function builtMetaOf(upload, read = readFileSync) {
    try {
        return read(join(dirname(upload.path), META_FILE), 'utf8');
    } catch (error) {
        if (error?.code === 'ENOENT') return ''; // no meta.json beside the file (a refresh from another folder): access unknown, so no public copy
        throw error;
    }
}

function removeFromBucket(key) {
    console.log(`Deleting ${BUCKET_NAME}/${key}`);
    const result = runWrangler(wranglerDeleteArgs(key));
    if (result.error) throw result.error;
    if (result.status !== 0) throw new Error(`wrangler delete of ${key} exited with status ${result.status}.`);
}

/** Slice 806 B2: a book with no content folder is withdrawn: its live meta.json is read and written back with `withdrawn` (private bucket only, no public copy); no object is deleted. Throws when the live meta.json cannot be read. */
function withdrawInBucket(id) {
    const key = delistKey(id);
    const live = metaInBucket({ key });
    if (live === null) throw new Error(`${id}: no live meta.json to mark withdrawn`);
    const folder = mkdtempSync(join(tmpdir(), 'store-withdraw-'));
    try {
        const path = join(folder, META_FILE);
        writeFileSync(path, withdrawnMetaText(live));
        putToBucket({ name: META_FILE, key, path, contentType: 'application/json' });
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

function metaInBucket(upload) {
    const folder = mkdtempSync(join(tmpdir(), 'store-meta-'));
    try {
        const file = join(folder, 'live-meta.json');
        const result = runWrangler(['r2', 'object', 'get', `${BUCKET_NAME}/${upload.key}`, '--remote', '--file', file], true);
        if (result.error) throw result.error;
        return publishedStateFrom({ status: result.status, output: `${result.stdout}${result.stderr}` }) ? readFileSync(file, 'utf8') : null;
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

/**
 * Slice 281 (design 2): the `audio` object of each story's meta.json in the bucket, as `bucketAudio(id)`, from the live-state file (`--bucket-state <file>`, written by `--live-state` at the start of the job:
 * the ONE meta.json read per story in the whole job, whose wrangler errors other than "object not found" fail that step: `metaInBucket` -> `publishedStateFrom` in r2-wrangler.mjs returns null only for a
 * missing key and throws for auth, network or a missing bucket). A story with no entry has no listed track. Never a bucket request, so no run can read an error as "absent".
 */
export function bucketAudioFromState(state) {
    return (id) => state?.[id]?.audio ?? null;
}

function readBucketState(args) {
    const flag = args.indexOf('--bucket-state');
    if (flag === -1) throw new Error('--bucket-state <file> (the --live-state output) is required: it says which listening tracks the bucket lists.');
    return JSON.parse(readFileSync(args[flag + 1], 'utf8'));
}

function bucketAudioOf(args) {
    return bucketAudioFromState(readBucketState(args));
}

function packageInBucket(upload) {
    // Download to a file, not `--pipe`: the package is megabytes and would overflow the capture buffer.
    const folder = mkdtempSync(join(tmpdir(), 'store-head-'));
    try {
        const result = runWrangler(['r2', 'object', 'get', `${BUCKET_NAME}/${upload.key}`, '--remote', '--file', join(folder, 'probe')], true);
        if (result.error) throw result.error;
        return publishedStateFrom({ status: result.status, output: `${result.stdout}${result.stderr}` });
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

function packageSizeInBucket(upload) {
    const folder = mkdtempSync(join(tmpdir(), 'store-size-'));
    try {
        const file = join(folder, 'probe');
        const result = runWrangler(['r2', 'object', 'get', `${BUCKET_NAME}/${upload.key}`, '--remote', '--file', file], true);
        if (result.error) throw result.error;
        return publishedStateFrom({ status: result.status, output: `${result.stdout}${result.stderr}` }) ? statSync(file).size : null;
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

function writeSummary(text) {
    console.log(text);
    if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, `${text}\n`);
}

const sleep = (ms) => new Promise((done) => setTimeout(done, ms));

async function verify(args, root) {
    const built = readBuilt(root);
    applyAccessToBuiltMetas(root, built, readContentById(), { storeSafe: await storeSafeOf(args, process.env) }); // the same derived value as the upload run (idempotent), so verify never compares other ids than the upload wrote
    let behind = [];
    for (let attempt = 1; attempt <= VERIFY_ATTEMPTS; attempt++) {
        behind = stillBehind(built, await fetchLive(args, process.env));
        if (behind.length === 0) {
            writeSummary(`Verified: all ${built.length} built store books are live.`);
            return;
        }
        if (attempt < VERIFY_ATTEMPTS) await sleep(VERIFY_WAIT_MS);
    }
    throw new Error(`Still behind the live store: ${behind.map((item) => `${item.id} (built v${item.version}, live v${item.liveVersion})`).join(', ')}`);
}

function isManagedStory(id) {
    const managed = hashFromMeta(metaInBucket({ key: `${KEY_PREFIX}/${id}/${META_FILE}` })) !== null;
    if (!managed) console.log(`not delisting ${id}: its live meta.json has no contentHash (not published by this pipeline)`);
    return managed;
}

function packageProbe(id, from) {
    return highestPackage((version) => packageInBucket({ key: `${KEY_PREFIX}/${id}/${packageName(version)}` }), from);
}

async function writeLiveState(args) {
    const target = args[args.indexOf('--live-state') + 1];
    const storeIds = readContentBooks().filter((book) => book.kind === STORE_KIND).map((book) => book.id);
    const state = liveStateOf(await fetchLive(args, process.env), (id) => metaInBucket({ key: `${KEY_PREFIX}/${id}/${META_FILE}` }), packageProbe, storeIds);
    writeFileSync(target, JSON.stringify(state, null, 2));
    console.log(`Live store state of ${Object.keys(state).length} stories written to ${target}`);
}

/** The committed audio pack records of each content book, `[{ stem, id, packs: { language: version } }]` (books without an audio-cast.json or without records are left out). */
function readAudioRecords() {
    return readContentBooks().map((book) => {
        const castPath = join(CONTENT_ROOT, book.stem, AUDIO_CAST_FILE);
        const records = recordsOf(castPath, book.stem);
        return { stem: book.stem, id: book.id, packs: validPackVersions(records), listen: listenLanguages(records), takes: listenTakes(records) };
    }).filter((book) => Object.keys(book.packs).length > 0);
}

/** Pure (Slice 409): the languages whose committed `audioPacks` record carries a listening track length (the track is committed beside the clips and staged by `BookBuilder stage-listen`). */
export function listenLanguages(records) {
    return Object.entries(records ?? {}).filter(([, record]) => Number(record?.listenSeconds) > 0).map(([language]) => language).sort();
}

/** Pure (Slice 771 E3): language to the take of its committed listening track, for the records that carry one (none: today's file name). */
export function listenTakes(records) {
    return Object.fromEntries(Object.entries(records ?? {}).filter(([, record]) => Number(record?.listenSeconds) > 0 && Number(record?.listenTake) > 0).map(([language, record]) => [language, Number(record.listenTake)]));
}

/** The `audioPacks` records of one audio-cast.json; an unreadable file is warned about and skipped so one bad book does not stop the others. */
function recordsOf(castPath, stem) {
    if (!existsSync(castPath)) return {};
    try {
        return JSON.parse(readFileSync(castPath, 'utf8')).audioPacks ?? {};
    } catch (error) {
        console.warn(`warning: ${stem} ${AUDIO_CAST_FILE} is unreadable (${error.message}); no audio pack is built for it`);
        return {};
    }
}

/** Pure: `{ language: version }` for the records whose version is a positive integer (a missing or malformed one would read as NaN, forever behind). */
export function validPackVersions(records) {
    const entries = Object.entries(records ?? {}).map(([language, record]) => [language, Number(record?.version)]);
    return Object.fromEntries(entries.filter(([, version]) => Number.isInteger(version) && version > 0));
}

/** `--audio-behind`: prints one `<stem> <language>` line for each audio pack the live store lacks (dino-store.yml fetches only those books' clips from the content store and packs them) and `<stem> <language> track` for each live pack whose committed listening track is not live (Slice 409). */
async function printAudioBehind(args) {
    const complete = completeIdsOf(args, true);
    audioBehindLines(onlyCompleteBooks(readAudioRecords(), complete), await fetchLive(args, process.env), bucketAudioOf(args)).forEach((line) => console.log(line));
}

/** Slice 786 A4: the address that asks the Worker to update its book tables (next to the list; STORE_API_URL overrides the host). */
export function syncUrlOf(env = process.env) {
    return `${env.STORE_API_URL ?? STORE_API_URL}/sync`;
}

/**
 * Slice 786 A4: asks the Worker to update its book tables now (after the uploads and the delisting). Throws one clear line when the key is
 * missing, the call fails or the Worker answers anything but 200. The key is never printed.
 */
export async function syncBookTables(env = process.env, fetcher = fetch) {
    const key = env.BOOK_SYNC_TOKEN;
    if (!key) throw new Error('Book tables were not updated: BOOK_SYNC_TOKEN is not set for this step.');
    let response;
    try {
        response = await fetcher(syncUrlOf(env), { method: 'POST', headers: { 'X-Book-Sync-Key': key } });
    } catch (error) {
        throw new Error(`Book tables were not updated: the call to the Worker failed (${error instanceof Error ? error.name : 'error'}).`);
    }
    if (response.status !== 200) throw new Error(`Book tables were not updated: the Worker answered ${response.status} (401 = wrong or missing BOOK_SYNC_TOKEN on the Worker).`);
    console.log('Book tables updated.');
}

/** `--write-edition --root <store folder> --id <story id>`: writes the edition of that folder's meta.json beside it and prints its file name (the PC upload script sends it before meta.json). Writes nothing to any bucket. */
function writeEditionFile(args) {
    const id = valueOf(args, '--id');
    const root = valueOf(args, '--root');
    if (!id || !root) throw new Error('--write-edition needs --root <store folder> and --id <story id>.');
    const written = putEdition({ id }, join(resolve(root), id), { put: () => {}, warn: (line) => { throw new Error(line); } });
    if (written === null) throw new Error(`${id}: meta.json has no usable version, so no edition was written.`);
    console.log(written);
}

async function main() {
    const args = process.argv.slice(2);
    if (args.includes('--sync-tables')) return syncBookTables();
    if (args.includes('--write-edition')) return writeEditionFile(args); // Slice 806 A1: for tools/dino/upload-store-story.ps1
    if (args.includes('--refresh-readers')) return runReaderRefresh(args);
    if (args.includes('--live-state')) return writeLiveState(args);
    if (args.includes('--audio-behind')) return printAudioBehind(args);
    const rootFlag = args.indexOf('--root');
    const root = resolve(rootFlag === -1 ? 'artifacts/store' : args[rootFlag + 1]);
    if (args.includes('--verify')) return verify(args, root);
    if (args.includes('--by-book')) return publishByBook(args, root);
    const dryRun = args.includes('--dry-run');
    if (!dryRun && !process.env.CLOUDFLARE_API_TOKEN) {
        throw new Error('CLOUDFLARE_API_TOKEN is not set, so no store book was published.');
    }
    if (!dryRun && !process.env.CLOUDFLARE_ACCOUNT_ID) throw new Error('CLOUDFLARE_ACCOUNT_ID is required when CLOUDFLARE_API_TOKEN is set.');
    const built = readBuilt(root);
    const bucketAudio = dryRun && !args.includes('--bucket-state') ? () => null : bucketAudioOf(args); // Slice 281: which tracks the bucket's meta.json lists (read once, by --live-state)
    const body = await fetchLiveBody(args, process.env);
    const live = withBucketListen(liveFromApi(body), built.map((book) => book.id), bucketAudio);
    const contentById = readContentById();
    const gated = gatePlan(root, built, {
        live, contentById,
        writerNames: writerNamesFromApi(body), // Slice 776 A1
        storeSafe: await storeSafeOf(args, process.env), // Slice 346: follows the live switch on every run
        state: !dryRun || args.includes('--bucket-state') ? readBucketState(args) : null, // Slice 470: needs the bucket state, so a dry run without it skips addedAt
        complete: completeIdsOf(args, !dryRun), // Slice 277: fail closed, only a book with a complete audio verdict uploads anything
        readers: readerVerdictOf(args, !dryRun), // Slice 801
    });
    const deletions = args.includes('--delist') ? plannedDeletions(built, live) : [];
    if (dryRun) {
        gated.forEach((item) => console.log(`${item.outcome}: ${item.id} built v${item.version}, live ${item.liveVersion ?? 'none'}`));
        deletions.forEach((story) => console.log(`delist: ${story.id} (${story.title ?? 'untitled'}), no content folder`));
        return;
    }
    const io = bucketIo(root);
    checkDeletionLimit(deletions, live);
    const { plan, uploaded, refreshed, errors } = await uploadGated(root, built, gated, { live, bucketAudio, cleanupContent: contentById }, io);
    const delist = await delistGone(deletions, io);
    errors.push(...delist.errors);
    writeSummary(summaryText(plan, uploaded, refreshed, delist.delisted));
    errors.push(...planErrors(plan, args));
    if (errors.length > 0) throw new Error(errors.map((error) => error.message).join(' | '));
}

/** The live stories to delist: managed by this pipeline and with no content folder at all. */
function plannedDeletions(built, live) {
    return planDeletions(built, live, { contentIds: new Set(readContentBooks().map((book) => book.id)), isManaged: isManagedStory });
}

/** The real bucket work behind uploadGated and delistGone (tests pass their own). */
function bucketIo(root) {
    return {
        api: lazyFreeBucketApi(process.env),
        put: withPublicCopy(putToBucket, { putFree: putToFreeBucket, readMeta: builtMetaOf }),
        remove: removeFromBucket,
        withdraw: withdrawInBucket, // Slice 806 B2
        packageExists: packageInBucket,
        packageSize: packageSizeInBucket,
        liveMeta: metaInBucket,
        insideChecker: (plan) => liveInsideChecker(plan, root, storeBaseOf(process.env)), // Slice 693 A3: one parallel ask of the live store, not a wrangler download per picture
    };
}

/**
 * Writes access, addedAt and the pruned audio list into the built metas (local folders only, so also on --dry-run) and returns the gated upload plan.
 * `ctx` is `{ live, writerNames (null from an older Worker), contentById, storeSafe, state (null skips addedAt), complete (null on a dry run without a verdict), readers (the same, Slice 801) }`.
 */
export function gatePlan(root, built, { live, writerNames, contentById, storeSafe, state, complete, readers = null }) {
    applyAccessToBuiltMetas(root, built, contentById, { storeSafe }); // Slice 346: free or paid and the product id, from book.json
    if (readers) applyReadersToBuiltMetas(root, built, readers); // Slice 801: the older apps each pack is listed for, the same lists --refresh-readers writes
    if (state) applyAddedAtToBuiltMetas(root, built, state, new Date().toISOString()); // Slice 470: when each book first went live
    pruneBuiltMetas(root, built, live);
    const planned = planStoreUploads(built, live);
    const audioChecked = complete ? refuseAudioGaps(planned, complete) : planned;
    return refuseUnnamedWriters(audioChecked, live, (id) => builtMetaFor(root, id), writerNames); // Slice 776 A1
}

/** Cleans the paid books' public files, then uploads and refreshes what the gated plan says, from the built folders of `built` only. Returns `{ plan, uploaded, refreshed, errors }`. */
export async function uploadGated(root, built, gated, { live, bucketAudio, cleanupContent }, io) {
    const publishing = new Set(gated.filter((item) => item.outcome === Outcome.Upload).map((item) => item.id));
    const paid = planPaidCleanup(root, built, { publishing, contentById: cleanupContent, live });
    const cleanup = await deletePaidPublicFiles([...paid.targets.keys()], io.api, undefined, (id) => paid.targets.get(id)); // Slice 570: before any upload, so a paid meta.json never goes up while a public copy exists
    const errors = [...paid.errors, ...cleanup.errors];
    const plan = gated.filter((item) => !cleanup.blocked.has(item.id) && !paid.blocked.has(item.id));
    warnUnsentAudio(plan, root);
    const audioExists = (upload) => audioUploadExists(live, upload, bucketAudio); // Slice 265: the live list says which zips are in the bucket (none is downloaded to ask); Slice 281: a track is live only when the bucket's meta.json lists it (no request)
    const insideExists = await io.insideChecker(plan);
    if (insideExists.error) errors.push(insideExists.error);
    const { put, packageExists, packageSize, liveMeta, preview } = io;
    const uploaded = runStep(() => runUploads(plan, root, { put, packageExists, audioExists, packageSize, preview, editions: true }), errors);
    const refreshed = runStep(() => runMetaRefresh(plan, root, { put, liveMeta, packageExists, audioExists, insideExists, preview, editions: true }), errors);
    return { plan, uploaded, refreshed, errors };
}

/** Runs one upload step; its failure is kept in `errors` and what it did before failing is returned. */
function runStep(step, errors) {
    try {
        return step();
    } catch (error) {
        errors.push(error);
        return error.done ?? [];
    }
}

/**
 * Slice 806 B2: a book with no content folder is withdrawn FIRST (its meta.json is marked), so it is closed at once; the public host is gated on that mark (worker/files-gate.ts), so a
 * failed public cleanup (a purge token, a listing) can no longer keep a withdrawn book open. The old public cleanup that is still here runs afterwards, for the books just withdrawn, and
 * only reports its errors (B3 removes it).
 */
export async function delistGone(deletions, io) {
    const errors = [];
    const delisted = runStep(() => runDeletions(deletions, { withdraw: io.withdraw }), errors);
    const done = new Set(delisted);
    const cleanup = await deleteBeforeDelisting(deletions.filter((story) => done.has(story.id)), io.api);
    errors.push(...cleanup.errors);
    return { delisted, errors };
}

/** The errors a finished plan stands for: a built book without a valid version, and books refused for their audio. */
function planErrors(plan, args) {
    const errors = [];
    if (plan.some((item) => item.outcome === Outcome.Invalid)) errors.push(new Error('A built store book has no valid version in meta.json.'));
    const refused = plan.filter((item) => item.outcome === Outcome.AudioGap).map((item) => item.id);
    if (refused.length > 0) errors.push(new Error(refusalMessage(refused, judgedIdsOf(args))));
    plan.filter((item) => item.outcome === Outcome.NoAuthorNames).forEach((item) => errors.push(new Error(unnamedWritersMessage(item.id, item.unnamed)))); // Slice 776 A1
    return errors;
}

// ---- Slice 801 part A: the store list names every older app that reads the whole story of a pack ----

/** The two fields of a pack in meta.json that the apps read (ReaderSchema.cs): the reader it was built by, and the older readers it may be offered to. */
const READER_FIELD = 'Schema-version';
const OLDER_READERS_FIELD = 'Compatibility-Schema-Versions';
const PACK_MANIFEST = 'manifest.json';
const ZIP_ENTRY_SIGNATURE = 0x04034b50;
const ZIP_ENTRY_HEADER = 30;
const ZIPS_AT_ONCE = 6;

const packKey = (id, language) => `${String(id).toLowerCase()}/${language}`;
const ownReaderOf = (info) => (Number.isInteger(info?.[READER_FIELD]) ? info[READER_FIELD] : 1);
const olderReadersOf = (info) => (Array.isArray(info?.[OLDER_READERS_FIELD]) ? info[OLDER_READERS_FIELD] : []);

/** Pure: the `check-schema --verdict` file as `Map<"<id>/<language>", { stem, version, bytes, readers }>`. Throws on a file that is broken or names no pack (a crashed check leaves an empty one). */
export function readerVerdictFrom(text) {
    const { packs } = JSON.parse(text);
    if (!Array.isArray(packs) || packs.length === 0) throw new Error('The reader verdict names no pack, so nothing is published from it.');
    const whole = (pack) => STORY_ID_PATTERN.test(String(pack?.id).toLowerCase()) && typeof pack.stem === 'string' && typeof pack.language === 'string' && Number.isInteger(pack.version)
        && Array.isArray(pack.readers) && pack.readers.every((reader) => Number.isInteger(reader) && reader > 0);
    if (!packs.every(whole)) throw new Error('The reader verdict has a pack that cannot be read, so nothing is published from it.');
    return new Map(packs.map((pack) => [packKey(pack.id, pack.language), pack]));
}

/** The verdict of the `--reader-verdict <file>` argument; null only when it is not `required` and absent (a dry run). Without it an uploading run would take the older apps out of the list again. */
export function readerVerdictOf(args, required, read = (path) => readFileSync(path, 'utf8')) {
    const flag = args.indexOf('--reader-verdict');
    if (flag !== -1 && args[flag + 1]) return readerVerdictFrom(read(args[flag + 1]));
    if (required) throw new Error('--reader-verdict <file> is required: BookBuilder check-schema --verdict says which older apps each sound pack is listed for.');
    return null;
}

/** Pure: one listed pack with `readers` added to its older readers, never one newer than the pack's own; `info` itself when that adds nothing. */
export function withReaders(info, readers) {
    const listed = olderReadersOf(info);
    const added = readers.filter((reader) => reader < ownReaderOf(info) && !listed.includes(reader));
    return added.length === 0 ? info : { ...info, [OLDER_READERS_FIELD]: [...listed, ...added].sort((a, b) => a - b) };
}

/** Pure: a built meta.json text with the readers of the verdict. Throws when the verdict does not hold a listed pack at its version: publishing it would hide that language from the older apps again. */
export function withVerdictReaders(metaText, id, verdict) {
    const meta = JSON.parse(metaText);
    if (!meta.audio || typeof meta.audio !== 'object') return metaText;
    const audio = Object.fromEntries(Object.entries(meta.audio).map(([language, info]) => {
        const judged = verdict.get(packKey(id, language));
        if (judged?.version !== info?.version) throw new Error(`${id}: the reader verdict does not hold sound pack ${language} v${info?.version}, so nothing of the book was published.`);
        return [language, withReaders(info, judged.readers)];
    }));
    return `${JSON.stringify({ ...meta, audio }, null, 2)}\n`;
}

function applyReadersToBuiltMetas(root, built, verdict) {
    for (const { id } of built) {
        const path = join(root, id, META_FILE);
        if (existsSync(path)) writeFileSync(path, withVerdictReaders(readFileSync(path, 'utf8'), id, verdict));
    }
}

/** Pure: the manifest inside a sound pack zip. BookBuilder (AudioPacks.WriteZip) puts it first, stored, with its size in its own header; a zip that is anything else throws. */
export function manifestOfPack(zip) {
    const nameEnd = ZIP_ENTRY_HEADER + (zip.length > ZIP_ENTRY_HEADER ? zip.readUInt16LE(26) : 0);
    const first = nameEnd > ZIP_ENTRY_HEADER && zip.readUInt32LE(0) === ZIP_ENTRY_SIGNATURE && zip.toString('utf8', ZIP_ENTRY_HEADER, nameEnd) === PACK_MANIFEST;
    const size = first ? zip.readUInt32LE(18) : 0;
    const stored = first && zip.readUInt16LE(8) === 0 && size > 0;
    if (!stored) throw new Error(`the zip does not start with a stored ${PACK_MANIFEST}`);
    const start = nameEnd + zip.readUInt16LE(28);
    return JSON.parse(zip.toString('utf8', start, start + size));
}

/** Pure: whether two manifests have the same story clips: the same language and, at every position, the same text and the same clip. The spoken title and ending lines are not compared: an older app may miss those. */
export function sameStoryClips(live, committed) {
    const clipsOf = (manifest) => (manifest?.entries ?? []).map(({ index, hash, clip }) => JSON.stringify([index, hash, clip])).sort();
    const clips = clipsOf(committed);
    return clips.length > 0 && live?.language === committed.language && JSON.stringify(clipsOf(live)) === JSON.stringify(clips);
}

/** The manifest of a live pack, from its zip in the bucket (read only; the zip is removed again). */
async function liveManifest(id, language, info, folder) {
    const name = `audio-${language}-v${info.version}.zip`;
    const item = { key: `${KEY_PREFIX}/${id}/${name}`, bytes: info.bytes, file: `${id}-${name}` };
    const result = await fetchOne(item, folder);
    if (result.state === 'failed') throw new Error(`${name} could not be read: ${result.why}`);
    try {
        return manifestOfPack(readFileSync(join(folder, item.file)));
    } finally {
        rmSync(join(folder, item.file), { force: true });
    }
}

function committedManifest(stem, language) {
    return JSON.parse(readFileSync(join(CONTENT_ROOT, stem, 'audio', language, PACK_MANIFEST), 'utf8'));
}

const sameJson = (left, right) => JSON.stringify(left) === JSON.stringify(right);

/**
 * Pure (Slice 800 B1): the listing of a live pack that IS the committed one (its live version and size equal the record's) with the two reader fields a full run would write: the record's `schema` fields, beside which
 * `withReaders` then adds the verdict's older readers. Nothing is lowered or removed: a live own number above the record's, or a record with no `schema`, leaves `info` as it is, and an older reader the live list has and the record
 * lacks stays. Returns `info` itself when nothing changes. Only these two fields change; version, size and listening track stay.
 */
export function raisedInfo(info, record) {
    const schema = record?.schema;
    const committed = record && record.version === info?.version && record.bytes === info?.bytes;
    const own = schema?.[READER_FIELD];
    const older = schema?.[OLDER_READERS_FIELD];
    if (!committed || !Number.isInteger(own) || own < ownReaderOf(info) || !Array.isArray(older) || !older.every(Number.isInteger)) return info;
    const kept = olderReadersOf(info).filter((reader) => reader < own && !older.includes(reader));
    const listed = kept.length === 0 ? older : [...older, ...kept].sort((a, b) => a - b);
    const raised = { ...info, [READER_FIELD]: own, [OLDER_READERS_FIELD]: listed };
    return sameJson(raised, info) ? info : raised;
}

/** `raisedInfo` for a pack whose verdict line is the live one; a record that cannot be read raises nothing (and never stops the older readers being listed). */
function raisedOf(info, judged, committedRecord) {
    if (judged.version !== info.version || judged.bytes !== info.bytes) return info;
    try {
        return raisedInfo(info, committedRecord(judged.stem, judged.language));
    } catch {
        return info; // no-fallback: an unreadable record raises nothing; the older readers are listed all the same
    }
}

/** One live pack: `{ language, info }` with the readers it may have, plus `why` when it stays as it is although it lacks some, and `error` when that could not be told. */
async function judgeLivePack(id, language, info, verdict, { sameClips, committedRecord = () => null, complete = null }) {
    const judged = verdict.get(packKey(id, language));
    if (!judged) return { language, info, why: 'not in the reader verdict' };
    const raised = complete?.has(String(id).toLowerCase()) ? raisedOf(info, judged, committedRecord) : info;
    const listed = withReaders(raised, judged.readers);
    if (listed === info) return { language, info };
    try {
        const committed = info.version === judged.version && info.bytes === judged.bytes;
        if (!committed && !(await sameClips(id, language, info, judged.stem))) return { language, info, why: 'its story clips are not the committed ones' };
        return { language, info: listed };
    } catch (error) {
        return { language, info, why: 'its zip could not be read', error: `${id} ${language}: ${error instanceof Error ? error.message : String(error)}` };
    }
}

/**
 * Slice 800 B1: `complete` (the ids of the audio verdict that are complete, or null) and `committedRecord(stem, language)` (the committed `audioPacks` record) also let a live pack that IS the committed one get the record's
 * reader fields, so a raised app number is listed for an unchanged pack with no zip sent. A book not in `complete`, a record that cannot be read or one that is not the live pack's raises nothing, and the older readers below still go in.
 * Adds the readers of the verdict to the packs that are live now, book by book. `io`: `liveMeta(story)` (the live meta.json text), `sameClips(id, language, info, stem)` (is a live pack that is not the committed one
 * made of the committed story clips?), `putMeta(id, text)`. Only the older-readers field changes. One book or pack that fails is named and the others go on. Returns `{ books, packs, errors }`: the ids written,
 * and every live pack as `{ id, language, before, after, why }`.
 */
export async function refreshReaders(live, verdict, { liveMeta, sameClips, putMeta, committedRecord, complete }) {
    const result = { books: [], packs: [], errors: [] };
    for (const { id, ...story } of live) {
        try {
            const meta = JSON.parse(liveMeta({ id, ...story }) ?? 'null');
            if (meta === null) throw new Error('its meta.json is not in the bucket');
            const before = meta.audio ?? {};
            const judged = await inParallel(Object.entries(before), ZIPS_AT_ONCE, ([language, info]) => judgeLivePack(id, language, info, verdict, { sameClips, committedRecord, complete }));
            result.errors.push(...judged.filter((pack) => pack.error).map((pack) => pack.error));
            if (judged.some(({ language, info }) => info !== before[language])) {
                putMeta(id, `${JSON.stringify({ ...meta, audio: Object.fromEntries(judged.map(({ language, info }) => [language, info])) }, null, 2)}\n`);
                result.books.push(id);
            }
            result.packs.push(...judged.map(({ language, info, why }) => ({ id, language, before: before[language], after: info, why })));
        } catch (error) {
            result.errors.push(`${id}: ${error instanceof Error ? error.message : String(error)}`);
        }
    }
    return result;
}

/** Pure: what a refresh did, one line per reader: how many packs now name it, and how many still do not and why. */
export function readersSummary({ books, packs }, readers) {
    const offered = (info, reader) => ownReaderOf(info) === reader || olderReadersOf(info).includes(reader);
    const lines = readers.map((reader) => {
        const added = packs.filter((pack) => !offered(pack.before, reader) && offered(pack.after, reader)).length;
        const hidden = packs.filter((pack) => !offered(pack.after, reader));
        const whyOf = (pack) => (ownReaderOf(pack.after) < reader ? 'made for an older reader' : pack.why ?? 'the reader misses a story sentence or has not the language');
        const reasons = [...Map.groupBy(hidden, whyOf)].map(([why, group]) => `${group.length} ${why} (${[...new Set(group.map((pack) => pack.language))].sort().join(' ')})`);
        return `- reader ${reader}: ${added} pack(s) added, ${hidden.length} of ${packs.length} still not listed${reasons.length > 0 ? `: ${reasons.join('; ')}` : ''}`;
    });
    return [`Sound packs listed for older apps: the meta.json of ${books.length} book(s).`, ...lines].join('\n');
}

function putMetaText(id, text) {
    const folder = mkdtempSync(join(tmpdir(), 'store-readers-'));
    try {
        const upload = metaUpload({ id }, folder);
        writeFileSync(upload.path, text);
        putEdition({ id }, folder, { put: putToBucket }); // Slice 806 A1: the reader fields changed, so this is a new edition with the same files
        putToBucket(upload);
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

/** `--refresh-readers` (see the usage above): the live list says which books there are, each book's meta.json in the bucket is what is changed. */
async function runReaderRefresh(args) {
    const dryRun = args.includes('--dry-run');
    if (!dryRun && (!process.env.CLOUDFLARE_API_TOKEN || !process.env.CLOUDFLARE_ACCOUNT_ID)) throw new Error('CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are required, so no pack was listed for an older app.');
    const verdict = readerVerdictOf(args, true);
    const zips = mkdtempSync(join(tmpdir(), 'store-packs-'));
    try {
        const result = await refreshReaders(await fetchLive(args, process.env), verdict, {
            liveMeta: dryRun ? (story) => JSON.stringify({ audio: story.audio }) : ({ id }) => metaInBucket(metaUpload({ id }, '')),
            sameClips: async (id, language, info, stem) => sameStoryClips(await liveManifest(id, language, info, zips), committedManifest(stem, language)),
            putMeta: dryRun ? (id) => console.log(`would re-send meta.json of ${id}`) : putMetaText,
            committedRecord: (stem, language) => recordsOf(join(CONTENT_ROOT, stem, AUDIO_CAST_FILE), stem)[language] ?? null,
            complete: completeIdsOf(args, false), // Slice 800 B1: no audio verdict (or an unreadable one) raises no number; the older readers are listed all the same
        });
        const readers = [...new Set([...verdict.values()].flatMap((pack) => pack.readers))].sort((a, b) => a - b);
        writeSummary(`${dryRun ? 'Dry run, nothing written. ' : ''}${readersSummary(result, readers)}`);
        if (!dryRun && process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `refreshed=${result.books.length}\n`);
        if (result.errors.length > 0) throw new Error(`${result.errors.length} book(s) or pack(s) keep the reader list they had: ${result.errors.join('; ')}`);
    } finally {
        rmSync(zips, { recursive: true, force: true });
    }
}

// ---- Slice 711 part B: book by book, so what is finished is live and stays ----

const BOOK_BUILDER = 'tools/dino/DinoReader.BookBuilder';
const CONTENT_TOOL = 'tools/dino/content/content.mjs';
const MANIFEST_INCLUDE = 'content/dino/*/audio/*/manifest.json';
/** The plain files every book pull places for all books, as .github/actions/dino-content does (a test holds the two lists together). */
export const PLAIN_INCLUDES = ['content/dino/*/*', 'content/dino/*/pictures/**', 'content/dino/*/characters/**', 'content/dino/*/inside/**', 'content/dino/*/quick/**'];
const READ_KEY_NAMES = ['DINO_CONTENT_R2_ACCOUNT_ID', 'DINO_CONTENT_R2_READ_ACCESS_KEY_ID', 'DINO_CONTENT_R2_READ_SECRET_ACCESS_KEY'];
const SECRET_NAME = /^(CLOUDFLARE_|DINO_CONTENT_R2_|DINOREADER_PLAY_|ASC_API_|MS_SUBMISSION_)/;

/** Pure: the environment without any secret; the .NET builds and the content pull never see the stores' or the bucket's keys. */
export function toolEnv(env) {
    return Object.fromEntries(Object.entries(env).filter(([name]) => !SECRET_NAME.test(name)));
}

/** Takes the content store read key out of `env` (so no later child process inherits it) and returns it for the pull alone. */
export function takeReadKeys(env) {
    const keys = {};
    for (const name of READ_KEY_NAMES) {
        if (env[name] !== undefined) keys[name] = env[name];
        delete env[name];
    }
    return keys;
}

/** Pure: the `--audio-behind` lines as `Map<stem, [{ language, trackOnly }]>`. */
export function parseBehind(text) {
    const behind = new Map();
    for (const line of text.split('\n').map((entry) => entry.trim()).filter((entry) => entry !== '')) {
        const [stem, language, kind] = line.split(/\s+/);
        behind.set(stem, [...(behind.get(stem) ?? []), { language, trackOnly: kind === TRACK_ONLY }]);
    }
    return behind;
}

/** Pure: the books in the order they are done: those with audio behind first, then the rest (a changed text or listing is only seen by building), each group by stem. */
export function bookOrder(books, behind) {
    const sorted = [...books].sort((a, b) => a.stem.localeCompare(b.stem));
    return [...sorted.filter((book) => behind.has(book.stem)), ...sorted.filter((book) => !behind.has(book.stem))];
}

/** Pure: what one book's pull places: every manifest and plain file, its high-res pictures, and for its packs behind the track and (unless only the track is) the clips. */
export function includesFor(stem, pairs) {
    const audio = pairs.flatMap(({ language, trackOnly }) => [
        `content/dino/${stem}/audio/${language}/listen-${language}-v*.m4a`, // also matches -t<k> files
        ...(trackOnly ? [] : [`content/dino/${stem}/audio/${language}/**`]),
    ]);
    return [MANIFEST_INCLUDE, ...PLAIN_INCLUDES, `content/dino/${stem}/high-res/**`, ...audio];
}

/**
 * Builds all the packs of one book into its own staging folder and copies them to `storeRoot` only when every pair went through. Returns null, or `<stem>/<language|record|listen>`.
 * `bookBuilder(args)` runs one BookBuilder command and returns its exit code. A held-back book keeps its committed record: the one build-audio rewrote names a pack version that was never staged.
 */
export function buildAudioPacks(stem, pairs, { bookBuilder, stageRoot, storeRoot, contentRoot = CONTENT_ROOT }) {
    if (pairs.length === 0) return null;
    const record = join(contentRoot, stem, AUDIO_CAST_FILE);
    const committed = existsSync(record) ? readFileSync(record) : null;
    const stage = join(stageRoot, stem);
    rmSync(stage, { recursive: true, force: true });
    const failure = stagePacks(stem, pairs, stage, bookBuilder, () => committed !== null && !committed.equals(readFileSync(record)));
    if (failure !== null) {
        if (committed !== null) writeFileSync(record, committed);
        return failure;
    }
    if (existsSync(stage)) cpSync(stage, storeRoot, { recursive: true });
    return null;
}

function stagePacks(stem, pairs, stage, bookBuilder, recordChanged) {
    for (const { language, trackOnly } of pairs) {
        if (trackOnly) {
            console.log(`audio track only: ${stem} ${language}`); // the pack is live at this version: no clips are fetched and nothing is zipped again
            continue;
        }
        if (bookBuilder(['build-audio', stem, '--lang', language, '--out', stage]) !== 0) {
            console.log(`::error::The audio pack of ${stem} [${language}] could not be built.`);
            return `${stem}/${language}`;
        }
        console.log(`audio pack built: ${stem} ${language}`);
    }
    // The pack record build-audio wrote is the committed one: clips that differ from it would give another pack version than the track on the PC was built for.
    if (recordChanged()) {
        console.log(`::error::The clips of ${stem} differ from its committed audioPacks record: run on the PC: dotnet run --project ${BOOK_BUILDER} -- build-listen-all ${stem}, then content.mjs push and commit the new content.lock (the pull-request check check-audio-record.mjs catches this before merge).`);
        return `${stem}/record`;
    }
    const languages = pairs.map((pair) => pair.language).join(',');
    if (bookBuilder(['stage-listen', stem, '--lang', languages, '--out', stage]) !== 0) {
        console.log(`::error::The committed listening tracks of ${stem} [${languages}] could not be staged.`);
        return `${stem}/listen`;
    }
    return null;
}

/**
 * One book, start to finish: pull, all its packs, its build, its upload. A book whose packs did not all build, or that did not build, is not uploaded at all.
 * `steps`: `fetch(stem, pairs)` (throws), `packs(stem, pairs)` (the failure or null), `build(stem)` (the exit code), `publish(book)`, `discard(book)` (removes its built folder).
 */
export async function publishBook(book, pairs, { fetch: pull, packs, build, publish, discard }) {
    pull(book.stem, pairs);
    const audioFailed = packs(book.stem, pairs);
    if (audioFailed !== null) {
        discard(book);
        return { audioFailed };
    }
    const status = build(book.stem);
    if (status !== 0) {
        discard(book);
        return { status };
    }
    return { status, ...(await publish(book)) };
}

/** Exit 2 (a book skipped as invalid) stays 2 unless a build broke (anything else: 1). */
function worstStatus(current, status) {
    if (status === 0 || current === 1) return current;
    return status === 2 ? 2 : 1;
}

/**
 * Runs `publishOne(book, pairs)` book after book. One that fails is named and the rest go on; once `outOfTime()` no further book starts and the rest are `left`.
 * Returns `{ built, audioFailed, buildStatus, failed, left, plan, uploaded, refreshed }`.
 */
export async function runByBook(books, behind, { publishOne, outOfTime }) {
    const result = { built: 0, audioFailed: [], buildStatus: 0, failed: [], left: [], plan: [], uploaded: [], refreshed: [] };
    for (const [index, book] of books.entries()) {
        if (outOfTime()) {
            result.left = books.slice(index).map((rest) => rest.stem);
            break;
        }
        console.log(`--- book ${index + 1} of ${books.length}: ${book.stem}`);
        try {
            addOutcome(result, book, await publishOne(book, behind.get(book.stem) ?? []));
        } catch (error) {
            console.log(`::error::${book.stem}: ${error instanceof Error ? error.message : String(error)}`);
            result.failed.push(book.stem);
        }
    }
    return result;
}

function addOutcome(result, book, { audioFailed, status = 0, plan = [], uploaded = [], refreshed = [], errors = [] }) {
    if (audioFailed) {
        result.audioFailed.push(audioFailed);
        return;
    }
    result.buildStatus = worstStatus(result.buildStatus, status);
    if (status !== 0) {
        console.log(`::error::${book.stem}: the book build ended with exit ${status}, so it was not uploaded.`);
        result.failed.push(book.stem);
        return;
    }
    result.built++;
    result.plan.push(...plan);
    result.uploaded.push(...uploaded);
    result.refreshed.push(...refreshed);
    errors.forEach((error) => console.log(`::error::${book.stem}: ${error.message}`));
    if (errors.length > 0) result.failed.push(book.stem);
}

/**
 * Uploads one book that was just built, and only that book. A meta.json listing a pack that is neither live nor built here would take that language's sound out of the store
 * (pruneUnbuiltAudio), so such a book is refused: a book goes up with all its packs or not at all.
 */
export async function publishBuiltBook(id, root, ctx, io) {
    const folder = join(root, id);
    const metaPath = join(folder, META_FILE);
    if (!existsSync(metaPath)) throw new Error(`${id}: the build wrote no meta.json, so nothing of it was published.`);
    const { removed } = pruneUnbuiltAudio(readFileSync(metaPath, 'utf8'), folder, ctx.live.find((story) => story.id === id)?.audio);
    if (removed.length > 0) throw new Error(`${id}: meta.json lists audio pack(s) ${removed.join(', ')} that are neither live nor built in this run, so nothing of it was published.`);
    const built = [{ id, version: JSON.parse(readFileSync(metaPath, 'utf8')).version }];
    const gated = gatePlan(root, built, ctx);
    const own = new Map([...ctx.contentById].filter(([contentId]) => contentId === id));
    const outcome = await uploadGated(root, built, gated, { ...ctx, cleanupContent: own }, io);
    return { ...outcome, errors: [...outcome.errors, ...planErrors(outcome.plan, ctx.args)] };
}

/** BookBuilder's progress lines (stems, language codes and numbers only). */
const BUILDER_PROGRESS = /^(?:built [a-z0-9-]+ (?:v\d+(?: \(rewrote the committed starter\))?|audio [A-Za-z-]+ v\d+ \(\d+ bytes\))|staged [a-z0-9-]+ listening track [A-Za-z-]+ v\d+)$/;
/** The line that names a skipped book (the workflow greps it): the head is safe, the problems after it can quote the book. */
const SKIPPED_BOOK_LINE = /^(::error::store book [a-z0-9-]+ is invalid and was skipped \(not built, not uploaded\): )(.*)$/;

const LANGUAGE_KEY = '[A-Za-z]{2,3}(?:-[A-Za-z0-9]+)?';
/** Slice 719: BookBuilder's fixed reasons about a book.json (StoreValidation.cs): numbers, language codes and theme ids only, never a book's words. */
const BOOK_JSON_REASONS = [
    'needs a title, an author and a credit line',
    'needs an English blurb \\(blurbs\\.en\\)',
    'needs one or two themes \\([a-z-]+(?:, [a-z-]+)*\\)',
    'lists the same theme twice',
    'has \\d+ themes(?:; a store book has at most \\d+)?',
    'has an invalid age range -?\\d+--?\\d+',
    `blurbs\\.${LANGUAGE_KEY} is blank(?:; the store drops it \\(write the blurb or remove the key\\))?`,
    `blurbs\\.${LANGUAGE_KEY} is \\d+ characters(?:; the store keeps at most \\d+)?`,
    `blurbs\\.${LANGUAGE_KEY} is language number \\d+(?:; the store keeps at most \\d+ languages and drops the rest)?`,
];
/** The fixed reasons that start with the stem alone (StoreValidation.cs, BookCommands.TitlesProblem). */
const STEM_REASONS = [
    'has no story\\.md',
    'has no titles\\.json \\(its title in every other language, so the app needs no row for it\\)',
    'has \\d+ pages(?: but \\d+ pictures|; a store book has \\d+ to \\d+)?',
];
/**
 * Slice 750 part F: the fixed reasons about a book's inside pictures, high-res pictures and shared id (StoreBuilder.cs `InsidePictures`, HighResPack.cs, BookCommands.IdProblems).
 * They hold stems, ids, file names, numbers and fixed words only, so they stay whole in the public log instead of `<text hidden>`.
 */
const PICTURE_REASONS = [
    '[a-z0-9-]+/inside has none of the \\d+ small page pictures; make them with: pwsh tools/dino/prepare-story-pictures\\.ps1 content/dino/[a-z0-9-]+/pictures content/dino/[a-z0-9-]+ \\d+ -Inside',
    '[a-z0-9-]+/inside has \\d+ of the \\d+ small page pictures; publish all of them or none',
    '[a-z0-9-]+/inside/[A-Za-z0-9._-]+ is not a JPEG with a readable size',
    '[a-z0-9-]+/inside/[A-Za-z0-9._-]+ is \\d+x\\d+, not \\d+x\\d+',
    '[a-z0-9-]+/high-res/[A-Za-z0-9._-]+ is not a readable JPEG',
    '[a-z0-9-]+ has a complete high-res/ folder but its pictures are pointers, not the files \\(run: node tools/dino/content/content\\.mjs pull --dir content/dino --include "content/dino/[a-z0-9-]+/high-res/\\*\\*"\\); not built, so no book is published without its high-res pack',
    'the books [a-z0-9-]+(?:, [a-z0-9-]+)* share the id [A-Za-z0-9_-]+',
];
const FIXED_REASON = new RegExp(`^(?:[a-z0-9-]+(?:/book\\.json (?:${BOOK_JSON_REASONS.join('|')})| (?:${STEM_REASONS.join('|')}))|${PICTURE_REASONS.join('|')})$`);
/** BookBuilder joins a book's problems with "; ", which a few fixed reasons also hold: those are not split there. */
const NEXT_PROBLEM = /; (?!a store book has |the store (?:drops it|keeps at most) |make them with: |publish all of them or none|not built, so no book is published)/;
/** A failure whose message can quote the book: what failed and the exception type stay, the rest goes. */
const CUT_REASONS = [
    /^([a-z0-9-]+ (?:does|did) not build: )./,
    /^([a-z0-9-]+ has an invalid id )./,
    /^([a-z0-9-]+\/book\.json (?:has an unknown theme|blurbs has the language key) )./,
    /^([a-z0-9-]+\/titles\.json needs a title for exactly the other languages )./,
    /^([a-z0-9-]+: the high-res pictures could not be read )./,
    /^(::error::The (?:audio pack|listening track) of [a-z0-9-]+ \[[A-Za-z-]+\] could not be (?:built|staged): (?:[A-Za-z]+Exception: )?)./,
    /^((?:Unhandled exception\. )?(?:[A-Za-z]+\.)*[A-Za-z]+Exception: )./,
];

/** The part of a reason that is safe in the public log, or null when it is none of the known ones. */
function knownReason(text) {
    if (FIXED_REASON.test(text)) return text;
    const head = CUT_REASONS.map((pattern) => pattern.exec(text)?.[1]).find(Boolean);
    return head ? `${head}${HIDDEN}` : null;
}

function hideProblem(problem) {
    const known = knownReason(problem);
    if (known !== null) return known;
    const safe = hideBookText(problem);
    return safe === LINE_HIDDEN ? HIDDEN : safe;
}

/** Pure: BookBuilder output for the public log (Slice 675 part C4): hide-book-text.mjs, keeping the progress lines, the name of a skipped book and the known reasons above. */
export function hideBuilderText(text) {
    return text.split('\n').map((raw) => {
        const line = raw.replace(/\r$/, '');
        if (BUILDER_PROGRESS.test(line)) return line;
        const skipped = SKIPPED_BOOK_LINE.exec(line);
        return skipped ? `${skipped[1]}${skipped[2].split(NEXT_PROBLEM).map(hideProblem).join('; ')}` : knownReason(line) ?? hideBookText(line);
    }).join('\n');
}

/** Runs one BookBuilder command of the already built project, with no secret in its environment. Its output is shown with the book sentences hidden; `build`'s errors are also kept in `errorsFile`. */
export function bookBuilderRunner(errorsFile, { spawn = spawnSync, out = process.stdout, err = process.stderr } = {}) {
    return (commandArgs) => {
        const result = spawn('dotnet', ['run', '--no-build', '--project', BOOK_BUILDER, '--configuration', 'Release', '--', ...commandArgs],
            { stdio: ['ignore', 'pipe', 'pipe'], encoding: 'utf8', env: toolEnv(process.env), maxBuffer: 64 * 1024 * 1024 });
        if (result.error) throw result.error;
        const errors = hideBuilderText(result.stderr);
        out.write(hideBuilderText(result.stdout));
        err.write(errors);
        if (commandArgs[0] === 'build') appendFileSync(errorsFile, errors);
        return result.status ?? 1;
    };
}

/** Pulls one book's files. `--overwrite`: a build of an earlier book may have rewritten a text file, which on the runner is simply put back to the pinned one. */
function bookPuller(readKeys) {
    return (stem, pairs) => {
        const includes = includesFor(stem, pairs).flatMap((pattern) => ['--include', pattern]);
        const result = spawnSync(process.execPath, [CONTENT_TOOL, 'pull', '--from-bucket', '--overwrite', '--dir', CONTENT_ROOT, ...includes],
            { stdio: 'inherit', env: { ...toolEnv(process.env), ...readKeys } });
        if (result.error) throw result.error;
        if (result.status !== 0) throw new Error(`the content store pull of ${stem} failed (exit ${result.status})`);
    };
}

function valueOf(args, flag) {
    const at = args.indexOf(flag);
    if (at === -1 || !args[at + 1]) throw new Error(`${flag} <value> is required with --by-book.`);
    return args[at + 1];
}

/** Pure: whether no further book may start: `minutes` after `startedSeconds` (the job's start, epoch seconds). Throws on a value that is not a number, so a broken clock never means "no limit". */
export function deadlineOf(startedSeconds, minutes, nowMs = Date.now) {
    const end = (Number(startedSeconds) + Number(minutes) * 60) * 1000;
    if (!(end > 0) || !(Number(startedSeconds) > 0)) throw new Error(`--started "${startedSeconds}" and --stop-after-minutes "${minutes}" must be numbers.`);
    return () => nowMs() >= end;
}

/** Pure: the step outputs the workflow's later steps read. */
export function byBookOutputs({ built, audioFailed, buildStatus, failed, left }) {
    return ['ran=true', `built=${built}`, `audio_failed=${audioFailed.join(' ')}`, `build_status=${buildStatus}`, `failed=${failed.join(' ')}`, `left=${left.join(' ')}`].join('\n');
}

/** What `publishBook` does with one book, in its order. `published` collects the ids that went up in this run. */
function bookSteps(root, ctx, { readKeys, io, published }) {
    const bookBuilder = bookBuilderRunner(valueOf(ctx.args, '--build-errors'));
    const stageRoot = mkdtempSync(join(tmpdir(), 'audio-stage-'));
    const idOf = (book) => String(book.id).toLowerCase();
    return {
        fetch: bookPuller(readKeys),
        packs: (stem, pairs) => buildAudioPacks(stem, pairs, { bookBuilder, stageRoot, storeRoot: root }),
        build: (stem) => bookBuilder(['build', stem, '--live', valueOf(ctx.args, '--bucket-state')]),
        publish: async (book) => {
            const outcome = await publishBuiltBook(idOf(book), root, ctx, io);
            published.add(idOf(book));
            return outcome;
        },
        discard: (book) => rmSync(join(root, idOf(book)), { recursive: true, force: true }),
    };
}

/** Pure: the `--packs` value of BookBuilder, `<language>:<pack version>,...`, or `-` for none. */
export function packsArgOf(audio) {
    const pairs = Object.keys(audio).sort().map((language) => `${language}:${audio[language]}`);
    return pairs.length === 0 ? '-' : pairs.join(',');
}

/**
 * Slice 804 A1: builds the missing preview files of one book. `needs(stem, packs)` runs `preview-needs` (the cut's proof and the clip files it needs: `{ status, clips }`), `pullClips(stem, clips)` fetches
 * only those clips, `build(args)` runs `build-preview ... --out <outRoot>` (files land in `<outRoot>/<id>/`). Any failure throws, so the caller leaves the book unpublished. No step here holds a Cloudflare key.
 */
export function previewPreparer({ needs, pullClips, build, outRoot }) {
    return (stem, { version, needPackage, audio }) => {
        const packs = packsArgOf(audio);
        const found = needs(stem, packs);
        if (found.status !== 0) throw new Error(`the cut of ${stem} failed its proof, or a language could not be cut (exit ${found.status})`);
        if (found.clips.length > 0) pullClips(stem, found.clips);
        const status = build(['build-preview', stem, '--version', String(version), ...(needPackage ? ['--package'] : []), '--packs', packs, '--out', outRoot]);
        if (status !== 0) throw new Error(`build-preview of ${stem} exited ${status}`);
    };
}

/** `preview-needs` of the built project with no secret in its environment: its stderr is shown with the book sentences hidden, its stdout is the clip list (paths only). */
function runPreviewNeeds(stem, packs) {
    const result = spawnSync('dotnet', ['run', '--no-build', '--project', BOOK_BUILDER, '--configuration', 'Release', '--', 'preview-needs', stem, '--packs', packs],
        { stdio: ['ignore', 'pipe', 'pipe'], encoding: 'utf8', env: toolEnv(process.env), maxBuffer: 64 * 1024 * 1024 });
    if (result.error) throw result.error;
    process.stderr.write(hideBuilderText(result.stderr));
    return { status: result.status ?? 1, clips: checkedNeedsOf(stem, result.stdout) };
}

/** Slice 808 A: `clipLinesOf`, but a path the builder named that the pull would not take throws (numbers only): never a silent gap between the builder's list and the pull, so a needed file cannot become a stub. */
export function checkedNeedsOf(stem, stdout) {
    const clips = clipLinesOf(stem, stdout);
    const named = stdout.split('\n').filter((line) => line.trim().startsWith('content/dino/')).length;
    if (named !== clips.length) throw new Error(`preview-needs of ${stem} named ${named - clips.length} path(s) the pull would not take, so a file the package needs could become a stub`);
    return clips;
}

/** Pure: the file paths in `preview-needs` stdout (the clips, and since Slice 808 A the page pictures and cover the package build reads): only lines under `content/dino/<stem>/audio/`, `.../pictures/<file>` or exactly `.../cover.jpg` become pull patterns (anything else, such as a stray message, is never passed to `--include`). The list comes from the builder, so no second list is kept here. */
export function clipLinesOf(stem, stdout) {
    const audio = `content/dino/${stem}/audio/`;
    const pictures = `content/dino/${stem}/pictures/`;
    const cover = `content/dino/${stem}/cover.jpg`;
    return stdout.split('\n').map((line) => line.trim()).filter((line) => (line.startsWith(audio) || (line.startsWith(pictures) && !line.slice(pictures.length).includes('/')) || line === cover) && !line.includes('..') && !/[*?\[\]{}]/.test(line));
}

/** Pulls exactly the clip files named (the content store read key goes to the pull alone). */
function clipPuller(readKeys) {
    return (stem, clips) => {
        const result = spawnSync(process.execPath, [CONTENT_TOOL, 'pull', '--from-bucket', '--overwrite', '--dir', CONTENT_ROOT, ...clips.flatMap((clip) => ['--include', clip])],
            { stdio: 'inherit', env: { ...toolEnv(process.env), ...readKeys } });
        if (result.error) throw result.error;
        if (result.status !== 0) throw new Error(`the content store pull of the preview clips of ${stem} failed (exit ${result.status})`);
    };
}

const SIZE_PROBE = "fetch(process.argv[1], { method: 'HEAD', headers: { 'Cache-Control': 'no-cache' }, signal: AbortSignal.timeout(20000) }).then((r) => console.log(r.ok ? (r.headers.get('content-length') ?? '') : '')).catch(() => console.log(''))";

/**
 * Slice 808 C: the size of a LIVE preview package without downloading it: one HEAD request to the public store route (`<store>/<id>/preview?v=<n>`, the file the phones get), so no wrangler download and no book
 * bytes move. Returns null when it cannot be read (not live yet, no answer, no Content-Length): null never rebuilds anything. The child process has no secret in its environment.
 */
export function previewSizeOfLive({ id, version }, { run = spawnSync, base = storeBaseOf(process.env) } = {}) {
    if (!Number.isInteger(version) || version < 1) return null;
    const result = run(process.execPath, ['-e', SIZE_PROBE, `${base}/${id}/preview?v=${version}`], { encoding: 'utf8', env: toolEnv(process.env), timeout: 30_000 });
    const text = String(result?.stdout ?? '').trim();
    return result?.status === 0 && /^\d+$/.test(text) ? Number(text) : null;
}

/** The hook `uploadBook` and `runMetaRefresh` call as `preview(id, version, folder)` before a book's meta.json: see `ensurePreview`. */
function previewStepFor(books, live, io, { bookBuilder, readKeys }) {
    const stemOf = new Map(books.map((book) => [String(book.id).toLowerCase(), book.stem]));
    return (id, version, folder) => {
        const stem = stemOf.get(id);
        if (stem === undefined) throw new Error(`${id}: no content folder has this id, so its preview cannot be built`);
        const meta = JSON.parse(readFileSync(join(folder, META_FILE), 'utf8'));
        const outRoot = mkdtempSync(join(tmpdir(), 'preview-out-'));
        const prepare = previewPreparer({ needs: runPreviewNeeds, pullClips: clipPuller(readKeys), build: bookBuilder, outRoot });
        try {
            const sent = ensurePreview({ id, version, meta }, { exists: (upload) => io.packageExists(upload), prepare: (need) => prepare(stem, need), put: io.put, folderOf: (bookId) => join(outRoot, bookId), size: previewSizeOfLive });
            if (sent.length > 0) console.log(`preview of ${id}: sent ${sent.join(', ')}`);
            assertPreviewInBucket({ id, version, meta }, (upload) => io.packageExists(upload)); // Slice 804 B1: the guard asks the bucket for every file before meta.json goes up
        } finally {
            rmSync(outRoot, { recursive: true, force: true });
        }
    };
}

/** The paid books (starters too) whose public files are cleaned every run although this run did not upload them. */
async function cleanUnpublishedPaid(root, contentById, published, live, io) {
    const rest = new Map([...contentById].filter(([id]) => !published.has(id)));
    const paid = planPaidCleanup(root, [], { contentById: rest, live });
    const { errors } = await deletePaidPublicFiles([...paid.targets.keys()], io.api, 'the next run retries it', (id) => paid.targets.get(id));
    return errors;
}

/** `--by-book` (Slice 711 B): see the usage above. Delisting looks at every book; a book that was not built here is never written. */
async function publishByBook(args, root) {
    if (args.includes('--dry-run')) throw new Error('--dry-run is not supported with --by-book, so nothing was published or delisted.');
    if (!process.env.CLOUDFLARE_API_TOKEN || !process.env.CLOUDFLARE_ACCOUNT_ID) throw new Error('CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are required, so no store book was published.');
    const readKeys = takeReadKeys(process.env);
    const outOfTime = deadlineOf(valueOf(args, '--started'), valueOf(args, '--stop-after-minutes'));
    const behind = parseBehind(readFileSync(valueOf(args, '--behind'), 'utf8'));
    const books = readContentBooks();
    if (books.length === 0) throw new Error('No book was found in content/dino, so nothing was published or delisted.');
    const bucketAudio = bucketAudioOf(args);
    const body = await fetchLiveBody(args, process.env);
    const live = withBucketListen(liveFromApi(body), books.map((book) => book.id), bucketAudio);
    const contentById = readContentById();
    const storeSafe = await storeSafeOf(args, process.env);
    const ctx = { args, live, writerNames: writerNamesFromApi(body), bucketAudio, contentById, storeSafe, state: readBucketState(args), complete: completeIdsOf(args, true), readers: readerVerdictOf(args, true) };
    const io = bucketIo(root);
    io.preview = previewStepFor(books, live, io, { bookBuilder: bookBuilderRunner(valueOf(args, '--build-errors')), readKeys }); // Slice 804 A1
    const deletions = args.includes('--delist') ? plannedDeletions([], live) : [];
    checkDeletionLimit(deletions, live);
    mkdirSync(root, { recursive: true });
    const published = new Set();
    const steps = bookSteps(root, ctx, { readKeys, io, published });
    const result = await runByBook(bookOrder(books, behind), behind, { publishOne: (book, pairs) => publishBook(book, pairs, steps), outOfTime });
    await finishByBook(root, result, { contentById, published, live, deletions }, io);
}

/** After the last book: the other paid books' public files, the delistings, the summary and the outputs. */
async function finishByBook(root, result, { contentById, published, live, deletions }, io) {
    const errors = await cleanUnpublishedPaid(root, contentById, published, live, io);
    const delist = await delistGone(deletions, io);
    errors.push(...delist.errors);
    errors.forEach((error) => console.log(`::error::${error.message}`));
    if (errors.length > 0) result.failed.push('(public files or delisting)');
    writeSummary(summaryText(result.plan, result.uploaded, result.refreshed, delist.delisted));
    if (result.left.length > 0) writeSummary(`Out of time; not started in this run: ${result.left.join(', ')}. The daily run or a hand start continues.`);
    if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `${byBookOutputs(result)}\n`);
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
    main().catch((error) => {
        console.error(`::error::${error instanceof Error ? error.message : String(error)}`);
        process.exitCode = 1;
    });
}
