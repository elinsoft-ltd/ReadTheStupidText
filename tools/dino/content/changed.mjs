/**
 * Slice 675 part C: `content.mjs changed --base <ref>`.
 *
 * Prints the content paths (`content/dino/<book>/...`) that differ between the lock at `<ref>` and the lock on disk, each
 * with `added`, `changed` or `deleted`, by comparing the two text indexes and the `files.json` lists they name (only the
 * lists of books whose list differs are read). It prints paths only, never content.
 *
 * Exit 3 (`EXIT_NO_BASE`) when the base has no `content.lock`, or one with only the commit (no text index to compare):
 * a workflow treats that as "everything changed". A wrong ref or a head lock without a text index is a plain error (exit 1).
 */

import { CONTENT_ROOT, FILES_LIST_NAME, compareOrdinal, parseFilesList } from './layout.mjs';
import { LOCK_NAME, lockFileOf, parseLockFull, readLockFull } from './lock.mjs';
import { gitOut, gitSucceeds } from './repo.mjs';
import { fetchVerified, loadTextIndex } from './textindex.mjs';
import { assertStorePackages, createR2Client } from './store.mjs';

export const EXIT_NO_BASE = 3;
export const Status = { Added: 'added', Changed: 'changed', Deleted: 'deleted' };

export class NoBaseError extends Error {
    constructor(message) {
        super(message);
        this.exitCode = EXIT_NO_BASE;
    }
}

/** The lock at `ref`, or a `NoBaseError` naming why it cannot be compared. */
export function baseLockAt(cwd, ref) {
    if (!gitSucceeds(cwd, ['rev-parse', '--verify', '-q', `${ref}^{commit}`])) throw new Error(`--base ${ref} is not a commit here`);
    if (!gitSucceeds(cwd, ['cat-file', '-e', `${ref}:${LOCK_NAME}`])) throw new NoBaseError(`${ref} has no ${LOCK_NAME}: treat every content path as changed`);
    let lock;
    try {
        lock = parseLockFull(gitOut(cwd, ['show', `${ref}:${LOCK_NAME}`]));
    } catch (error) {
        throw new NoBaseError(`${LOCK_NAME} at ${ref} is not readable (${error.message}): treat every content path as changed`);
    }
    if (!lock.textIndex) throw new NoBaseError(`${LOCK_NAME} at ${ref} holds only a commit, no text index to compare: treat every content path as changed`);
    return lock;
}

const isList = (path) => path.endsWith(`/${FILES_LIST_NAME}`);

/** `Map<path, sha256>` of the text files of an index, leaving out the per-book lists (their binaries are compared instead). */
function textSide(index) {
    return new Map(index.files.filter((entry) => !isList(entry.path)).map((entry) => [entry.path, entry.sha256]));
}

function listEntry(index, book) {
    return index.files.find((entry) => entry.path === `${book}/${FILES_LIST_NAME}`);
}

async function addBinaries(client, index, book, side, sleep) {
    const entry = listEntry(index, book);
    if (!entry) return;
    for (const file of parseFilesList((await fetchVerified(client, entry, sleep)).toString('utf8'))) side.set(`${book}/${file.path}`, file.sha256);
}

/** Books whose `files.json` is on one side only or differs: only those lists are downloaded. */
function booksWithChangedLists(base, head) {
    const books = new Set([...base.files, ...head.files].filter((entry) => isList(entry.path)).map((entry) => entry.path.slice(0, entry.path.indexOf('/'))));
    return [...books].filter((book) => listEntry(base, book)?.sha256 !== listEntry(head, book)?.sha256);
}

/** `[{ status, path: '<book>/<rest>' }]` sorted by path. */
export function diffSides(base, head) {
    const out = [];
    for (const [path, sha] of head) {
        if (!base.has(path)) out.push({ status: Status.Added, path });
        else if (base.get(path) !== sha) out.push({ status: Status.Changed, path });
    }
    for (const path of base.keys()) if (!head.has(path)) out.push({ status: Status.Deleted, path });
    return out.sort((a, b) => compareOrdinal(a.path, b.path));
}

export async function changedPaths(client, baseLock, headLock, sleep) {
    if (baseLock.textIndex === headLock.textIndex) return [];
    const base = await loadTextIndex(client, baseLock.textIndex, baseLock.commit, sleep);
    const head = await loadTextIndex(client, headLock.textIndex, headLock.commit, sleep);
    const [baseSide, headSide] = [textSide(base), textSide(head)];
    for (const book of booksWithChangedLists(base, head)) {
        await addBinaries(client, base, book, baseSide, sleep);
        await addBinaries(client, head, book, headSide, sleep);
    }
    return diffSides(baseSide, headSide);
}

/** `deps.client`, `deps.cwd` and `deps.out` are for tests. Prints `<status>\t<path>` lines (or book folders with `--books`). */
export async function runChanged(options, deps = {}) {
    if (!options.values.base) throw new Error('changed needs --base <ref>');
    const cwd = deps.cwd ?? process.cwd();
    const out = deps.out ?? console.log;
    const baseLock = baseLockAt(cwd, options.values.base);
    const headLock = readLockFull(lockFileOf(options));
    if (!headLock.textIndex) throw new Error(`${LOCK_NAME} on disk holds only a commit: run content.mjs publish-text first`);
    if (!deps.client) assertStorePackages(); // after the base lock (exit 3 needs no packages) and just before the real client
    const client = deps.client ?? await createR2Client(process.env, undefined, { readOnly: true });
    const changes = await changedPaths(client, baseLock, headLock, deps.sleep);
    const books = [...new Set(changes.map((change) => change.path.slice(0, change.path.indexOf('/'))))];
    console.error(`[changed] ${options.values.base} to the lock on disk: ${changes.length} paths in ${books.length} books`);
    if (options.flags.has('books')) books.forEach((book) => out(`${CONTENT_ROOT}/${book}`));
    else changes.forEach((change) => out(`${change.status}\t${CONTENT_ROOT}/${change.path}`));
    return changes;
}
