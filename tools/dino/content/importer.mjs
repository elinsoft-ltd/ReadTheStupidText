/**
 * Slice 675 part A: the steps of `content.mjs import` and `content.mjs verify`, each a function that can be tested
 * with a fake bucket client and an in-memory tree.
 */

import { existsSync, mkdirSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';

import { FILES_LIST_NAME, assertLowerCaseExtension, buildFilesList, groupByBook, isTextPath, keyOf, sha256FromKey, sha256Hex, splitBookPath } from './layout.mjs';
import { Outcome, ensureUploaded, listFingerprints } from './store.mjs';

const PROGRESS_STEPS = 40;
const UPLOAD_CONCURRENCY = 8;
export const PRIVATE_GITIGNORE = '# Binary files live in the private bucket; this repo holds text and the per-book lists.\n*\n!*/\n!*.json\n!*.md\n!.gitignore\n!.gitattributes\n';
/** No clone converts line endings of the store's text files (the byte-identical proof of part B depends on it). */
export const PRIVATE_GITATTRIBUTES = '* -text\n';

/** A progress line writer: `[step n/N] label`, about 40 lines per step plus the last one. */
export function createProgress(step, total, write = (line) => console.error(line)) {
    let done = 0;
    const every = Math.max(1, Math.floor(total / PROGRESS_STEPS));
    write(`[${step}] 0/${total}`);
    return (label = '') => {
        done += 1;
        if (done % every === 0 || done === total) write(`[${step}] ${done}/${total} ${label}`.trimEnd());
    };
}

/**
 * Hashes every file of the tree. `read(entry)` returns the real bytes (an LFS pointer is its job to refuse).
 * Returns the text files (bytes kept, they go to the private repo) and the binary entries (list only).
 */
export function collectTree(tree, read, write) {
    const tick = createProgress('hash', tree.length, write);
    const text = new Map();
    const binary = [];
    for (const entry of tree) {
        assertLowerCaseExtension(entry.path);
        const bytes = read(entry);
        if (isTextPath(entry.path)) text.set(entry.path, bytes);
        else binary.push({ path: entry.path, sha256: sha256Hex(bytes), size: bytes.length, blob: entry.blob, source: entry });
        tick(entry.path);
    }
    return { text, binary };
}

/** Each book's `files.json` text, from the binary entries; a source file named `files.json` is refused. */
export function buildBookLists(binary, text) {
    for (const path of text.keys()) {
        if (splitBookPath(path).rel === FILES_LIST_NAME) throw new Error(`${path} collides with the per-book list name`);
    }
    const lists = new Map();
    for (const [book, entries] of groupByBook(binary)) lists.set(book, buildFilesList(entries));
    return lists;
}

export async function runPool(items, concurrency, task) {
    let next = 0;
    const worker = async () => {
        while (next < items.length) await task(items[next++]);
    };
    await Promise.all(Array.from({ length: Math.min(concurrency, items.length) }, worker));
}

/** Uploads every binary fingerprint once. Returns `{ uploaded, present, bytesUploaded }`. */
export async function uploadBinaries(client, binary, read, write) {
    const known = await listFingerprints(client);
    const queued = new Set();
    const tick = createProgress('upload', binary.length, write);
    const counts = { uploaded: 0, present: 0, bytesUploaded: 0 };
    await runPool(binary, UPLOAD_CONCURRENCY, async (entry) => {
        const key = keyOf(entry.sha256);
        if (queued.has(key)) counts.present += 1;
        else {
            queued.add(key);
            const outcome = await ensureUploaded(client, entry, () => read(entry.source), known);
            counts[outcome] += 1;
            if (outcome === Outcome.Uploaded) counts.bytesUploaded += entry.size;
        }
        tick(entry.path);
    });
    return counts;
}

/** Writes the private repo's tree: text files at their paths, one `files.json` per book, the `.gitignore`. */
export function writeStoreTree(outDir, text, lists, write) {
    const books = booksOf(text, lists);
    const keep = new Set([...text.keys()].map(toStorePath).concat([...lists.keys()].map((book) => `${book}/${FILES_LIST_NAME}`)));
    for (const book of books) removeStaleTextFiles(join(outDir, book), book, keep);
    const tick = createProgress('write', text.size + lists.size, write);
    for (const [path, bytes] of text) writeAt(join(outDir, toStorePath(path)), bytes, tick, path);
    for (const [book, list] of lists) writeAt(join(outDir, book, FILES_LIST_NAME), list, tick, `${book}/${FILES_LIST_NAME}`);
    writeFileSync(join(outDir, '.gitignore'), PRIVATE_GITIGNORE);
    writeFileSync(join(outDir, '.gitattributes'), PRIVATE_GITATTRIBUTES);
}

/**
 * Deletes only the text files (and `files.json`) of an earlier import that the new tree no longer has; every other
 * file (a binary pulled into the folder) stays. The clone check guarantees every text file there is tracked.
 */
function removeStaleTextFiles(folder, relative, keep) {
    if (!existsSync(folder)) return;
    for (const entry of readdirSync(folder, { withFileTypes: true })) {
        const rel = `${relative}/${entry.name}`;
        if (entry.isDirectory()) removeStaleTextFiles(join(folder, entry.name), rel, keep);
        else if (isTextPath(entry.name) && !keep.has(rel)) rmSync(join(folder, entry.name), { force: true });
    }
}

/** The book folders a store tree holds. */
export function booksOf(text, lists) {
    return new Set([...lists.keys(), ...[...text.keys()].map((path) => splitBookPath(path).book)]);
}

/** The private repo's tree is the `content/dino` tree itself: `content/dino/<book>/x` is `<book>/x`. */
export function toStorePath(path) {
    const { book, rel } = splitBookPath(path);
    return `${book}/${rel}`;
}

function writeAt(file, data, tick, label) {
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, data);
    tick(label);
}

export function summarise(text, binary) {
    const bytes = (sizes) => sizes.reduce((sum, size) => sum + size, 0);
    return {
        files: text.size + binary.length,
        textFiles: text.size,
        binaryFiles: binary.length,
        textBytes: bytes([...text.values()].map((b) => b.length)),
        binaryBytes: bytes(binary.map((entry) => entry.size)),
        distinctFingerprints: new Set(binary.map((entry) => entry.sha256)).size,
        books: new Set([...text.keys(), ...binary.map((entry) => entry.path)].map((path) => splitBookPath(path).book)).size,
    };
}

/** Every listed fingerprint must be in the bucket with the listed size; `deep` also hashes each object's bytes. */
export async function verifyLists(client, lists, { deep = false, write = (line) => console.error(line) } = {}) {
    write('[verify] listing the bucket');
    const known = await listFingerprints(client);
    const wanted = new Map();
    const problems = [];
    for (const [book, entries] of lists) {
        for (const entry of entries) {
            const key = keyOf(entry.sha256);
            const label = `${book}/${entry.path}`;
            if (wanted.has(key) && wanted.get(key).size !== entry.size) problems.push(`${label}: ${key} is also listed with ${wanted.get(key).size} bytes, here ${entry.size}`);
            if (!wanted.has(key)) wanted.set(key, { ...entry, book });
            if (!known.has(key)) problems.push(`${label}: ${key} is not in the bucket`);
            else if (known.get(key) !== entry.size) problems.push(`${label}: ${key} has ${known.get(key)} bytes, listed ${entry.size}`);
        }
    }
    if (deep && problems.length === 0) await deepCheck(client, wanted, problems, write);
    const unlisted = [...known.keys()].filter((key) => !wanted.has(key) && sha256FromKey(key)).length;
    return { listed: wanted.size, inBucket: known.size, unlisted, problems };
}

async function deepCheck(client, wanted, problems, write) {
    const tick = createProgress('verify --deep', wanted.size, write);
    await runPool([...wanted], UPLOAD_CONCURRENCY, async ([key, entry]) => {
        const bytes = await client.get(key);
        if (sha256Hex(bytes) !== entry.sha256) problems.push(`${entry.book}/${entry.path}: the bytes under ${key} do not hash to their fingerprint`);
        tick(key);
    });
}
