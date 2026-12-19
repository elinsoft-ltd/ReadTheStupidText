/**
 * Slice 675 part C: `content.mjs pull --from-bucket`, the route CI uses (no clone, no git access to the private repo).
 *
 * It reads the text index named on line 2 of `content.lock`, writes every text file, places the binaries that match
 * `--include`/`--book`, and writes a Git LFS pointer file (the bytes Git LFS writes) for every other listed binary, so a job
 * sees the same folder as a checkout without an LFS pull. Every object is checked against its fingerprint before it is written.
 *
 * Safety is the normal pull's: the folder is always given, refused while the repo around it tracks files in it, a listed path
 * must stay inside its book, and a file on disk is overwritten (or removed) only when its bytes are what an earlier bucket
 * pull wrote (`.content-pull-placed.json` in the folder); anything else is a local edit and is refused by name. Nothing is cached:
 * a cache of a public repo can be read by a pull request from a fork, so each run downloads again.
 */

import { existsSync, mkdirSync, readFileSync, readdirSync, statSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

import { createProgress, runPool } from './importer.mjs';
import { FILES_LIST_NAME, buildLfsPointer, keyOf, parseFilesList, sha256Hex } from './layout.mjs';
import { lockFileOf, readLockFull } from './lock.mjs';
import { assertNotTrackedAround, getWithRetry, matchesATextFile, matchesEntry, removeDropped, selectFiles, writeAtomic } from './pull.mjs';
import { bucketOf, createClientFor } from './buckets.mjs';
import { fetchTexts, loadTextIndex } from './textindex.mjs';

export const BUCKET_PLACED_RECORD = '.content-pull-placed.json';
const DOWNLOAD_CONCURRENCY = 8;
const MAX_SHOWN = 5;

function shown(paths) {
    return `${paths.slice(0, MAX_SHOWN).join(', ')}${paths.length > MAX_SHOWN ? ', ...' : ''}`;
}

/** Throws unless `dir` may be filled; returns the earlier record's `placed` map (empty for a new folder). */
export function assertBucketTarget(dir) {
    if (existsSync(join(dir, '.git'))) throw new Error(`refusing: ${dir} is a git clone; pull without --from-bucket there`);
    assertNotTrackedAround(dir);
    if (!existsSync(dir)) return new Map();
    if (!statSync(dir).isDirectory()) throw new Error(`refusing: ${dir} is not a folder`);
    const record = join(dir, BUCKET_PLACED_RECORD);
    if (existsSync(record)) return new Map(Object.entries(JSON.parse(readFileSync(record, 'utf8')).placed));
    if (readdirSync(dir).length > 0) throw new Error(`refusing: ${dir} is not empty and was not filled by an earlier pull --from-bucket`);
    return new Map();
}

/** `Map<book, entries[]>` from the verified `<book>/files.json` texts; a path listed as binary may not also be text. */
export function listsOfTexts(texts) {
    const lists = new Map();
    for (const [path, bytes] of texts) {
        const parts = path.split('/');
        if (parts.length === 2 && parts[1] === FILES_LIST_NAME) lists.set(parts[0], parseFilesList(bytes.toString('utf8')));
    }
    if (lists.size === 0) throw new Error(`the text index holds no <book>/${FILES_LIST_NAME}`);
    return lists;
}

function withBooks(lists, books) {
    for (const book of books) if (!lists.has(book)) throw new Error(`--book ${book} has no ${FILES_LIST_NAME} at this commit`);
    return books.length === 0 ? lists : new Map([...lists].filter(([book]) => books.includes(book)));
}

/**
 * Everything the folder must hold: `Map<path, { sha256, bytes?, download? }>`. `sha256` is that of the final bytes;
 * `download` (the listed entry) marks a binary to fetch, `bytes` is in memory (text, pointer stub).
 */
export function desiredFiles(texts, lists, books, includes) {
    const desired = new Map();
    const add = (path, value) => {
        if (desired.has(path)) throw new Error(`${path} is listed twice (as text and as binary, or in two lists)`);
        desired.set(path, value);
    };
    for (const [path, bytes] of texts) add(path, { sha256: sha256Hex(bytes), bytes });
    const wanted = new Set(selectFiles(withBooks(lists, books), includes).map((entry) => entry.path));
    for (const entry of selectFiles(lists, [])) {
        if (wanted.has(entry.path)) add(entry.path, { sha256: entry.sha256, download: entry });
        else {
            const stub = buildLfsPointer(entry.sha256, entry.size);
            add(entry.path, { sha256: sha256Hex(stub), bytes: stub });
        }
    }
    // Text files always come, so an include that matches only text (e.g. */audio/*/manifest.json) is matched too.
    if (wanted.size === 0 && !matchesATextFile([...texts.keys()], books, includes)) throw new Error('--include/--book match no listed file and no text file');
    return { desired, wanted: wanted.size };
}

/** Sorts the desired files into already right, to write, and conflicts (on disk, not what an earlier pull wrote). */
export function planBucketPull(desired, dir, previous) {
    const plan = { inPlace: 0, write: [], conflicts: [] };
    for (const [path, want] of desired) {
        const target = join(dir, path);
        const disk = existsSync(target) ? readFileSync(target) : null;
        const diskSha = disk ? sha256Hex(disk) : null;
        if (diskSha === want.sha256) plan.inPlace += 1;
        else {
            plan.write.push(path);
            if (disk && previous.get(path) !== diskSha) plan.conflicts.push(path);
        }
    }
    return plan;
}

/** Files the earlier pull wrote that the lists no longer hold: `remove` when untouched, `changed` when edited locally. */
export function planBucketRemovals(previous, desired, dir) {
    const plan = { remove: [], changed: [], absent: [] };
    for (const [path, sha256] of previous) {
        if (desired.has(path)) continue;
        if (!existsSync(join(dir, path))) plan.absent.push(path);
        else (sha256Hex(readFileSync(join(dir, path))) === sha256 ? plan.remove : plan.changed).push(path);
    }
    return plan;
}

async function placeDownloads(client, desired, paths, dir, next, { write, sleep }) {
    const groups = new Map();
    for (const path of paths) {
        const { download } = desired.get(path);
        if (download) (groups.get(download.sha256) ?? groups.set(download.sha256, { entry: download, paths: [] }).get(download.sha256)).paths.push(path);
    }
    const counts = { downloaded: 0, bytesDownloaded: 0 };
    const tick = createProgress('download', groups.size, write);
    await runPool([...groups.values()], DOWNLOAD_CONCURRENCY, async ({ entry, paths: targets }) => {
        const bytes = await getWithRetry(client, keyOf(entry.sha256), sleep);
        if (!matchesEntry(bytes, entry)) throw new Error(`${targets[0]}: the bucket's bytes do not match ${entry.sha256} (${bytes.length} bytes, listed ${entry.size})`);
        for (const path of targets) {
            writeAtomic(join(dir, path), bytes);
            next.set(path, entry.sha256);
        }
        counts.downloaded += 1;
        counts.bytesDownloaded += bytes.length;
        tick(targets[0]);
    });
    return counts;
}

function writeInMemory(desired, paths, dir, next) {
    let written = 0;
    for (const path of paths) {
        const { bytes, sha256 } = desired.get(path);
        if (!bytes) continue;
        writeAtomic(join(dir, path), bytes);
        next.set(path, sha256);
        written += 1;
    }
    return written;
}

function saveRecord(dir, lock, placed) {
    mkdirSync(dir, { recursive: true });
    writeFileSync(join(dir, BUCKET_PLACED_RECORD), `${JSON.stringify({ commit: lock.commit, textIndex: lock.textIndex, placed: Object.fromEntries(placed) })}\n`);
}

function refuseConflicts(plan, removals, options) {
    if (plan.conflicts.length > 0 && !options.flags.has('overwrite')) {
        throw new Error(`${plan.conflicts.length} files on disk differ from the list and were not written by a pull (nothing was changed; use --overwrite to replace them): ${shown(plan.conflicts)}`);
    }
    if (removals.changed.length > 0) {
        throw new Error(`${removals.changed.length} files the new list dropped were changed locally, so they are not removed (nothing was changed; delete or move them): ${shown(removals.changed)}`);
    }
}

/** `deps.client` (a bucket client with `get`) and `deps.sleep` are for tests; the real run builds the read-only client. */
export async function runPullFromBucket(options, deps = {}, write) {
    if (!options.values.dir) throw new Error('pull --from-bucket needs --dir <folder to fill> (never defaulted)');
    if (options.values.commit) throw new Error('pull --from-bucket takes the commit from content.lock; --commit is not supported');
    const dir = resolve(options.values.dir);
    const bucket = bucketOf(options);
    const previous = assertBucketTarget(dir);
    const lock = readLockFull(lockFileOf(options));
    if (!lock.textIndex) throw new Error(`content.lock holds only a commit: the bucket route needs the text index fingerprint on its second line (run content.mjs publish-text first)`);
    const client = deps.client ?? await createClientFor(bucket);
    console.error(`[pull --from-bucket] text index ${lock.textIndex.slice(0, 12)} of commit ${lock.commit.slice(0, 12)} into ${dir}`);
    const index = await loadTextIndex(client, lock.textIndex, lock.commit, deps.sleep);
    const texts = await fetchTexts(client, index.files, { write, sleep: deps.sleep });
    const { desired, wanted } = desiredFiles(texts, listsOfTexts(texts), options.values.book ?? [], options.values.include ?? []);
    const plan = planBucketPull(desired, dir, previous);
    const removals = planBucketRemovals(previous, desired, dir);
    refuseConflicts(plan, removals, options);
    const next = new Map(previous);
    for (const [path, want] of desired) if (!plan.write.includes(path)) next.set(path, want.sha256);
    let counts = { downloaded: 0, bytesDownloaded: 0 };
    let small = 0;
    try {
        small = writeInMemory(desired, plan.write, dir, next);
        counts = await placeDownloads(client, desired, plan.write, dir, next, { write, sleep: deps.sleep });
        removeDropped(dir, removals.remove);
        [...removals.remove, ...removals.absent].forEach((path) => next.delete(path));
    } finally {
        saveRecord(dir, lock, next);
    }
    const stubs = desired.size - texts.size - wanted;
    console.log(`pulled from the bucket at ${lock.commit}: ${texts.size} text files, ${wanted} binary files, ${stubs} pointer stubs; ${plan.inPlace} already in place, ${small} text or stub files written, ${counts.downloaded} downloaded (${counts.bytesDownloaded} bytes), ${removals.remove.length} removed`);
    return { text: texts.size, wanted, stubs, inPlace: plan.inPlace, removed: removals.remove.length, ...counts };
}
