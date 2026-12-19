/**
 * Slice 675 part B: `content.mjs pull`.
 *
 * Fills a folder with the private content at the pin in `content.lock`: the private repo is cloned (or moved to the
 * pin) into the folder, then every binary file its `files.json` lists is placed beside the text, from the machine
 * cache when it is there, else downloaded from the bucket (and kept in the cache).
 *
 * Safety: the folder is always given (`--dir`); it must be empty, or the top folder of a clone of the private repo.
 * A folder that holds tracked files of another repo (today's `content/dino` of the public repo) is refused, and a
 * non-empty folder that is not such a clone is refused. A file on disk that differs from the list and was not written by
 * an earlier pull is refused unless `--overwrite` is given; every refusal comes before HEAD or a file moves. When the
 * pin moves, a file the old list named and the new one dropped is removed only if its bytes still match the old list
 * (a locally changed one is refused); a file no list ever named is never removed.
 */

import { existsSync, mkdirSync, readFileSync, readdirSync, renameSync, rmdirSync, statSync, unlinkSync, writeFileSync } from 'node:fs';
import { dirname, isAbsolute, join, resolve } from 'node:path';

import { createProgress, runPool } from './importer.mjs';
import { FILES_LIST_NAME, PRIVATE_REPO, keyOf, parseFilesList, sha256Hex } from './layout.mjs';
import { lockFileOf, readLock } from './lock.mjs';
import { PLACED_RECORD, assertCloneOf, gitOut, gitShow, gitSucceeds, readRecord, unfinishedBranch, writeRecord } from './repo.mjs';
import { gitCommonDir } from './source.mjs';
import { createR2Client } from './store.mjs';

export const PRIVATE_REPO_URL = `https://github.com/${PRIVATE_REPO}.git`;
export const CACHE_FOLDER = 'dino-content-cache';
const CONTENT_PREFIX = 'content/dino/';
const DOWNLOAD_CONCURRENCY = 8;
const DOWNLOAD_TRIES = 3;
const RETRY_DELAY_MS = 500;
const MAX_SHOWN = 5;
const GIT_QUIET_CONFIG = ['-c', 'core.autocrlf=false', '-c', 'core.safecrlf=false'];

/** `*` matches inside a folder, `**` across folders, `?` one character; the rest is literal. */
export function globToRegExp(glob) {
    let out = '';
    for (let i = 0; i < glob.length; i++) {
        const c = glob[i];
        if (c === '*' && glob[i + 1] === '*') {
            const slash = glob[i + 2] === '/';
            out += slash ? '(?:.*/)?' : '.*';
            i += slash ? 2 : 1;
        } else if (c === '*') out += '[^/]*';
        else if (c === '?') out += '[^/]';
        else out += c.replace(/[.+^${}()|[\]\\]/g, '\\$&');
    }
    return new RegExp(`^${out}$`);
}

/** `path` is `<book>/<rest>`; a pattern may start with `content/dino/` as the old LFS `--include` pulls did. No pattern means all. */
export function matchesInclude(path, includes) {
    if (includes.length === 0) return true;
    return includes.some((glob) => globToRegExp(glob.startsWith(CONTENT_PREFIX) ? glob.slice(CONTENT_PREFIX.length) : glob).test(path));
}

/** A listed path must stay inside its book folder. */
export function assertSafeRelPath(path) {
    const parts = path.split('/');
    if (!path || isAbsolute(path) || path.includes('\\') || path.includes(':') || parts.some((part) => part === '' || part === '..' || part === '.')) {
        throw new Error(`unsafe path in ${FILES_LIST_NAME}: "${path}"`);
    }
}

function nearestExisting(path) {
    let current = resolve(path);
    while (!existsSync(current)) current = dirname(current);
    return current;
}

/** Throws when the repo around `dir` tracks any file under it (today's content/dino of the public repo). */
export function assertNotTrackedAround(dir) {
    const anchor = nearestExisting(dir);
    if (gitSucceeds(anchor, ['rev-parse', '--is-inside-work-tree']) && gitOut(anchor, ['ls-files', '--', resolve(dir)]) !== '') {
        throw new Error(`refusing: ${dir} holds files tracked by the repo around it (content/dino is still tracked in the public repo until Slice 675 part D removes it). While it is tracked, fetch audio and high-res files with git lfs pull --include "content/dino/<book>/audio/**" --exclude ""; to test pull, use another folder with --dir`);
    }
}

/**
 * Throws unless `dir` may be filled: a clean clone of the private repo (it is moved to the pin), or an empty or
 * missing folder that holds no file tracked by an enclosing repo. Returns 'update' or 'clone'.
 */
export function assertPullTarget(dir, repoUrl = PRIVATE_REPO_URL) {
    if (existsSync(join(dir, '.git'))) {
        assertCloneOf(dir, repoUrl);
        const dirty = gitOut(dir, ['status', '--porcelain']).split('\n').filter(Boolean);
        if (dirty.length > 0) throw new Error(`--dir ${dir} holds uncommitted changes, so it is not moved: ${dirty.slice(0, MAX_SHOWN).join(', ')}${dirty.length > MAX_SHOWN ? ', ...' : ''}`);
        return 'update';
    }
    assertNotTrackedAround(dir);
    if (existsSync(dir) && (!statSync(dir).isDirectory() || readdirSync(dir).length > 0)) {
        throw new Error(`refusing: ${dir} is not empty and not a clone of ${PRIVATE_REPO}`);
    }
    return 'clone';
}

/** Clones (or fetches) the private repo into `dir` so `commit` is available; HEAD and the files are not moved. */
export function fetchCommit(dir, repoUrl, commit, mode) {
    if (mode === 'clone') {
        mkdirSync(dirname(resolve(dir)), { recursive: true });
        gitShow(process.cwd(), ['clone', '--no-checkout', ...GIT_QUIET_CONFIG, repoUrl, resolve(dir)]);
    } else gitOut(dir, ['fetch', 'origin']);
    if (!gitSucceeds(dir, ['cat-file', '-e', `${commit}^{commit}`])) gitOut(dir, ['fetch', 'origin', commit]);
}

/** Detaches HEAD at `commit` (the text files move with it). */
export function moveTo(dir, commit) {
    gitOut(dir, [...GIT_QUIET_CONFIG, 'checkout', '-q', '--detach', commit]);
}

/** `Map<book, entries[]>` of every `<book>/files.json` at `commit`, read from git without moving HEAD (only `books` when given). */
export function readBookListsAt(dir, commit, books = []) {
    const lists = new Map();
    const folders = gitOut(dir, ['ls-tree', '-d', '--name-only', commit]).split('\n').filter(Boolean);
    for (const folder of folders) {
        if (books.length > 0 && !books.includes(folder)) continue;
        if (gitSucceeds(dir, ['cat-file', '-e', `${commit}:${folder}/${FILES_LIST_NAME}`])) lists.set(folder, parseFilesList(gitOut(dir, ['show', `${commit}:${folder}/${FILES_LIST_NAME}`])));
    }
    for (const book of books) if (!lists.has(book)) throw new Error(`--book ${book} has no ${FILES_LIST_NAME} at this commit`);
    if (lists.size === 0) throw new Error(`${dir} holds no <book>/${FILES_LIST_NAME} at this commit`);
    return lists;
}

/** `Map<book, entries[]>` of every `<book>/files.json` in the folder (only `books` when given). */
export function readBookLists(dir, books = []) {
    const lists = new Map();
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
        if (!entry.isDirectory() || entry.name === '.git' || (books.length > 0 && !books.includes(entry.name))) continue;
        const file = join(dir, entry.name, FILES_LIST_NAME);
        if (existsSync(file)) lists.set(entry.name, parseFilesList(readFileSync(file, 'utf8')));
    }
    for (const book of books) if (!lists.has(book)) throw new Error(`--book ${book} has no ${FILES_LIST_NAME} at this commit`);
    if (lists.size === 0) throw new Error(`${dir} holds no <book>/${FILES_LIST_NAME} at this commit`);
    return lists;
}

/** The listed binary files that pass the `--include` filter: `{ path: '<book>/<rest>', book, rel, sha256, size }`. */
export function selectFiles(lists, includes = []) {
    const wanted = [];
    for (const [book, entries] of lists) {
        for (const entry of entries) {
            assertSafeRelPath(entry.path);
            const path = `${book}/${entry.path}`;
            if (matchesInclude(path, includes)) wanted.push({ path, book, rel: entry.path, sha256: entry.sha256, size: entry.size });
        }
    }
    return wanted;
}

export function cacheFileOf(cacheDir, sha256) {
    return join(cacheDir, keyOf(sha256));
}

export function matchesEntry(bytes, entry) {
    return bytes.length === entry.size && sha256Hex(bytes) === entry.sha256;
}

export function writeAtomic(file, bytes) {
    mkdirSync(dirname(file), { recursive: true });
    const temp = `${file}.${process.pid}.tmp`;
    writeFileSync(temp, bytes);
    renameSync(temp, file);
}

/**
 * Sorts the wanted files: already right on disk, to place (grouped by fingerprint), and conflicts (a file on disk that
 * is neither the listed one nor one an earlier pull wrote: `previous` maps path to the earlier fingerprint).
 */
export function planPull(wanted, dir, previous, write) {
    const tick = createProgress('check', wanted.length, write);
    const plan = { inPlace: 0, needed: new Map(), conflicts: [], identical: [] };
    for (const entry of wanted) {
        const target = join(dir, entry.book, entry.rel);
        const disk = existsSync(target) ? readFileSync(target) : null;
        if (disk && matchesEntry(disk, entry)) plan.inPlace += 1;
        else {
            if (disk && previous.get(entry.path) !== sha256Hex(disk)) plan.conflicts.push(entry.path);
            if (!plan.needed.has(entry.sha256)) plan.needed.set(entry.sha256, { entry, targets: [], paths: [] });
            plan.needed.get(entry.sha256).targets.push(target);
            plan.needed.get(entry.sha256).paths.push(entry.path);
        }
        if (disk && matchesEntry(disk, entry)) plan.identical.push(entry);
        tick(entry.path);
    }
    return plan;
}

const DEFAULT_RETRY_SLEEP = (ms) => new Promise((done) => setTimeout(done, ms));

/** Reads one object, trying `DOWNLOAD_TRIES` times; `sleep` (tests inject a no-op) defaults to a real wait so a transient error is retried in every caller. */
export async function getWithRetry(client, key, sleep = DEFAULT_RETRY_SLEEP) {
    for (let attempt = 1; ; attempt++) {
        try {
            return await client.get(key);
        } catch (error) {
            if (attempt >= DOWNLOAD_TRIES) throw new Error(`${key}: download failed after ${attempt} tries: ${error.message}`);
            await sleep(RETRY_DELAY_MS * attempt);
        }
    }
}

function readCached(cacheDir, entry) {
    const file = cacheFileOf(cacheDir, entry.sha256);
    if (!existsSync(file)) return null;
    const bytes = readFileSync(file);
    return matchesEntry(bytes, entry) ? bytes : null;
}

/** Places each needed fingerprint at its targets, from the cache or the bucket. Returns the counts. */
export async function placeFiles(needed, cacheDir, getClient, { write, sleep = (ms) => new Promise((done) => setTimeout(done, ms)), onPlaced = () => {} } = {}) {
    const counts = { fromCache: 0, downloaded: 0, bytesDownloaded: 0 };
    const tick = createProgress('download', needed.size, write);
    await runPool([...needed.values()], DOWNLOAD_CONCURRENCY, async ({ entry, targets, paths }) => {
        let bytes = readCached(cacheDir, entry);
        if (bytes) counts.fromCache += 1;
        else {
            bytes = await getWithRetry(await getClient(), keyOf(entry.sha256), sleep);
            if (!matchesEntry(bytes, entry)) throw new Error(`${entry.path}: the bucket's bytes do not match ${entry.sha256} (${bytes.length} bytes, listed ${entry.size})`);
            writeAtomic(cacheFileOf(cacheDir, entry.sha256), bytes);
            counts.downloaded += 1;
            counts.bytesDownloaded += bytes.length;
        }
        for (const target of targets) writeAtomic(target, bytes);
        onPlaced(paths, entry.sha256);
        tick(entry.path);
    });
    return counts;
}

/**
 * P: `Map<path, sha256>` of what a pull last placed (or found identical) in the folder, from the record in the clone's
 * own `.git`. A folder pulled before the record existed takes the lists on disk (its HEAD) as P. A new folder has none.
 */
export function placedOf(dir, mode) {
    if (mode !== 'update') return new Map();
    const record = readRecord(dir, PLACED_RECORD);
    if (record) return new Map(Object.entries(record.placed));
    return new Map(selectFiles(safeReadLists(dir)).map((entry) => [entry.path, entry.sha256]));
}

function savePlaced(dir, placed) {
    writeRecord(dir, PLACED_RECORD, { placed: Object.fromEntries(placed) });
}

function safeReadLists(dir) {
    try {
        return readBookLists(dir);
    } catch {
        return new Map();
    }
}

/**
 * Files the old list named that the new list dropped (inside the `--book`/`--include` filter): `remove` when the disk
 * bytes still match the old fingerprint, `changed` when they do not. A file no list ever named is never touched.
 */
export function planRemovals(previous, newAll, dir, book, includes) {
    const kept = new Set(newAll.map((entry) => entry.path));
    const plan = { remove: [], changed: [], absent: [] };
    for (const [path, sha256] of previous) {
        if (kept.has(path) || (book.length > 0 && !book.includes(path.slice(0, path.indexOf('/')))) || !matchesInclude(path, includes)) continue;
        const target = join(dir, path);
        if (!existsSync(target)) plan.absent.push(path);
        else (sha256Hex(readFileSync(target)) === sha256 ? plan.remove : plan.changed).push(path);
    }
    return plan;
}

export function removeDropped(dir, paths) {
    for (const path of paths) {
        unlinkSync(join(dir, path));
        for (let folder = dirname(join(dir, path)); folder.length > resolve(dir).length; folder = dirname(folder)) {
            if (readdirSync(folder).length > 0) break;
            rmdirSync(folder);
        }
    }
}

function shown(paths) {
    return `${paths.slice(0, MAX_SHOWN).join(', ')}${paths.length > MAX_SHOWN ? ', ...' : ''}`;
}

/** `deps.client` (a bucket client with `get`) and `deps.cacheDir` are for tests; the real run builds both. */
export async function runPull(options, deps = {}, write) {
    if (!options.values.dir) throw new Error('pull needs --dir <folder to fill> (never defaulted: today content/dino is tracked by the public repo)');
    const dir = resolve(options.values.dir);
    const repoUrl = options.values['repo-url'] ?? PRIVATE_REPO_URL;
    const commit = options.values.commit ?? readLock(lockFileOf(options));
    const cacheDir = deps.cacheDir ?? join(gitCommonDir(process.cwd()), CACHE_FOLDER);
    const mode = assertPullTarget(dir, repoUrl);
    const pendingBranch = mode === 'update' ? unfinishedBranch(dir) : null;
    if (pendingBranch) throw new Error(`${dir} holds a push of branch ${pendingBranch} that did not finish, so nothing was pulled: run push again with the same --dir to finish it`);
    const previous = placedOf(dir, mode);
    console.error(`[pull] ${mode === 'clone' ? 'cloning' : 'moving'} ${repoUrl} to ${commit.slice(0, 12)} in ${dir}`);
    fetchCommit(dir, repoUrl, commit, mode);
    const books = options.values.book ?? [];
    const includes = options.values.include ?? [];
    const wanted = selectFiles(readBookListsAt(dir, commit, books), includes);
    if (wanted.length === 0) throw new Error('--include/--book match no listed file');
    const plan = planPull(wanted, dir, previous, write);
    const removals = planRemovals(previous, selectFiles(readBookListsAt(dir, commit)), dir, books, includes);
    if (plan.conflicts.length > 0 && !options.flags.has('overwrite')) {
        throw new Error(`${plan.conflicts.length} files on disk differ from the list and were not written by a pull (nothing was changed, HEAD stays where it was; use --overwrite to replace them): ${shown(plan.conflicts)}`);
    }
    if (removals.changed.length > 0) {
        throw new Error(`${removals.changed.length} files the new list dropped were changed locally, so they are not removed (nothing was changed, HEAD stays where it was; delete or move them): ${shown(removals.changed)}`);
    }
    moveTo(dir, commit);
    console.error(`[pull] ${wanted.length} listed files: ${plan.inPlace} already in place, ${plan.needed.size} fingerprints to place`);
    let client = deps.client;
    const getClient = async () => (client ??= await createR2Client(process.env, undefined, { readOnly: true }));
    const next = new Map(previous);
    for (const entry of plan.identical) next.set(entry.path, entry.sha256);
    let counts;
    try {
        counts = await placeFiles(plan.needed, cacheDir, getClient, { write, sleep: deps.sleep, onPlaced: (paths, sha256) => paths.forEach((path) => next.set(path, sha256)) });
        removeDropped(dir, removals.remove);
        [...removals.remove, ...removals.absent].forEach((path) => next.delete(path));
    } finally {
        savePlaced(dir, next);
    }
    if (removals.remove.length > 0) console.log(`removed ${removals.remove.length} files the new list dropped (their bytes matched the old list): ${shown(removals.remove)}`);
    console.log(`pulled ${wanted.length} files at ${commit}: ${plan.inPlace} already in place, ${counts.fromCache} from the cache, ${counts.downloaded} downloaded (${counts.bytesDownloaded} bytes)`);
    return { wanted: wanted.length, ...counts, inPlace: plan.inPlace, removed: removals.remove.length };
}
