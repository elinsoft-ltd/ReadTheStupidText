/**
 * Slice 675 part C: the text of a private commit in the bucket.
 *
 * Every text file of a private commit (`.json`, `.md`, each `files.json`) is stored under its fingerprint, and a text
 * index (`{ version, commit, files: [{ path, sha256, size }] }`, sorted, paths relative to the private repo root) is stored
 * the same way. `content.lock` line 2 is the index's fingerprint, so CI reads the whole text tree with no git access.
 */

import { execFileSync } from 'node:child_process';

import { createProgress, runPool, uploadBinaries, verifyLists } from './importer.mjs';
import { assertSha256, compareOrdinal, isTextPath, keyOf, sha256Hex } from './layout.mjs';
import { assertSafeRelPath, getWithRetry } from './pull.mjs';
import { gitEnv, gitOut } from './repo.mjs';

export const TEXT_INDEX_VERSION = 1;
const COMMIT_PATTERN = /^[0-9a-f]{40}$/;
const MAX_GIT_OUTPUT_BYTES = 2 ** 30;
const TEXT_CONCURRENCY = 8;
const FILE_MODE_SYMLINK = '120000';
const TEXT_LIST_NAME = 'text-index';
const DEFAULT_SLEEP = (ms) => new Promise((done) => setTimeout(done, ms));

/** The index text: sorted by path, two-space JSON, LF, final newline. */
export function buildTextIndex(commit, entries) {
    if (!COMMIT_PATTERN.test(commit)) throw new Error(`text index: not a full commit id: ${commit}`);
    const files = entries.map(({ path, sha256, size }) => ({ path, sha256: assertSha256(sha256), size })).sort((a, b) => compareOrdinal(a.path, b.path));
    for (let i = 1; i < files.length; i++) if (files[i].path === files[i - 1].path) throw new Error(`text index: duplicate path ${files[i].path}`);
    return `${JSON.stringify({ version: TEXT_INDEX_VERSION, commit, files }, null, 2)}\n`;
}

/** `{ commit, files }`; every path must be `<book>/<rest>` and stay inside its folder. */
export function parseTextIndex(text) {
    const index = JSON.parse(text);
    if (index.version !== TEXT_INDEX_VERSION || !COMMIT_PATTERN.test(index.commit ?? '') || !Array.isArray(index.files)) throw new Error('unsupported text index');
    const files = index.files.map(({ path, sha256, size }) => {
        assertSafeRelPath(path);
        if (!path.includes('/') || !Number.isInteger(size) || size < 0) throw new Error(`text index: bad entry "${path}"`);
        return { path, sha256: assertSha256(sha256), size };
    });
    return { commit: index.commit, files };
}

/** Reads one object by its fingerprint: size and hash are checked before the bytes are used. */
export async function fetchVerified(client, entry, sleep = DEFAULT_SLEEP) {
    const bytes = await getWithRetry(client, keyOf(entry.sha256), sleep);
    if (bytes.length !== entry.size || sha256Hex(bytes) !== entry.sha256) throw new Error(`${entry.path}: the bucket's bytes do not match ${entry.sha256} (${bytes.length} bytes, listed ${entry.size})`);
    return bytes;
}

/** The text index with the given fingerprint (and, when `commit` is given, for that commit). */
export async function loadTextIndex(client, sha256, commit, sleep) {
    const bytes = await getWithRetry(client, keyOf(sha256), sleep ?? DEFAULT_SLEEP);
    if (sha256Hex(bytes) !== sha256) throw new Error(`the text index in the bucket does not match its fingerprint ${sha256}`);
    const index = parseTextIndex(bytes.toString('utf8'));
    if (commit && index.commit !== commit) throw new Error(`the text index ${sha256} is for commit ${index.commit}, content.lock names ${commit}`);
    return index;
}

/** `[{ path, blob, mode }]` of every text file inside a book folder of the commit. */
function listTextBlobs(dir, commit) {
    const listing = gitOut(dir, ['ls-tree', '-r', '-z', commit]);
    const blobs = [];
    for (const line of listing.split('\0').filter(Boolean)) {
        const tab = line.indexOf('\t');
        const [mode, type, blob] = line.slice(0, tab).split(' ');
        const path = line.slice(tab + 1);
        if (type !== 'blob' || !path.includes('/') || path.startsWith('.') || !isTextPath(path)) continue;
        if (mode === FILE_MODE_SYMLINK) throw new Error(`${path} is a symbolic link in the private repo`);
        assertSafeRelPath(path);
        blobs.push({ path, blob });
    }
    return blobs;
}

/** `[{ path, bytes }]` of every text file of `commit` in the clone `dir`, read in one `git cat-file --batch`. */
export function readTextFilesAt(dir, commit) {
    const blobs = listTextBlobs(dir, commit);
    if (blobs.length === 0) return [];
    const out = execFileSync('git', ['cat-file', '--batch'], { cwd: dir, input: `${blobs.map((b) => b.blob).join('\n')}\n`, maxBuffer: MAX_GIT_OUTPUT_BYTES, env: gitEnv() });
    const files = [];
    let offset = 0;
    for (const { path } of blobs) {
        const headerEnd = out.indexOf('\n', offset);
        const size = Number(out.subarray(offset, headerEnd).toString('utf8').split(' ')[2]);
        files.push({ path, bytes: out.subarray(headerEnd + 1, headerEnd + 1 + size) });
        offset = headerEnd + 1 + size + 1;
    }
    return files;
}

/**
 * Stores the text files of `commit` and their index in the bucket (an object already there is never uploaded again) and
 * checks them back. Returns `{ textIndex, files, counts }`; `textIndex` is what line 2 of `content.lock` holds.
 * `dryRun` builds the index and reads the bucket's listing only.
 */
export async function publishText(client, dir, commit, { write, dryRun = false } = {}) {
    const full = gitOut(dir, ['rev-parse', '--verify', `${commit}^{commit}`]);
    const files = readTextFilesAt(dir, full).map(({ path, bytes }) => ({ path, sha256: sha256Hex(bytes), size: bytes.length, source: bytes }));
    if (files.length === 0) throw new Error(`commit ${full} holds no text file inside a book folder`);
    const indexBytes = Buffer.from(buildTextIndex(full, files));
    const index = { path: TEXT_LIST_NAME, sha256: sha256Hex(indexBytes), size: indexBytes.length, source: indexBytes };
    if (dryRun) return { commit: full, textIndex: index.sha256, files: files.length, counts: null };
    const counts = await uploadBinaries(client, [...files, index], (source) => source, write);
    const checked = await verifyLists(client, new Map([[TEXT_LIST_NAME, [...files, index]]]), { write });
    if (checked.problems.length > 0) throw new Error(`after the upload:\n${checked.problems.join('\n')}`);
    return { commit: full, textIndex: index.sha256, files: files.length, counts };
}

/** Downloads and verifies every text file of an index; `Map<path, Buffer>`. */
export async function fetchTexts(client, entries, { write, sleep } = {}) {
    const texts = new Map();
    const tick = createProgress('text', entries.length, write);
    await runPool(entries, TEXT_CONCURRENCY, async (entry) => {
        texts.set(entry.path, await fetchVerified(client, entry, sleep));
        tick(entry.path);
    });
    return texts;
}
