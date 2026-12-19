/**
 * Slice 675 part E: `content.mjs bundle [--commit <sha>] [--lock <file>] [--dry-run]`.
 *
 * Mirrors the private repo into one git bundle file and keeps it in the bucket `dino-content-source`: the bundle under its
 * fingerprint (`sha256/..`, through `ensureUploaded`) and then a small entry `bundle/<commit>.json`
 * (`{ version, commit, textIndex, sha256, size }`, written with `If-None-Match: *`). The bucket has no delete, so an entry
 * already there is checked first and left alone before any bundle is made (a second bundle of the same commit would be a
 * different file and a permanent extra object). `push` calls `storeBundle` after its text upload and before it writes `content.lock`.
 * The mirror clone lives in a temporary folder that is always removed.
 */

import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

import { BUNDLE_PREFIX, sha256Hex } from './layout.mjs';
import { lockFileOf, readLockFull } from './lock.mjs';
import { PRIVATE_REPO_URL } from './pull.mjs';
import { gitOut, gitSucceeds } from './repo.mjs';
import { createR2Client, ensureUploaded } from './store.mjs';
import { publishText } from './textindex.mjs';

export const BUNDLE_ENTRY_VERSION = 1;
const COMMIT_PATTERN = /^[0-9a-f]{40}$/;
const SHA256_PATTERN = /^[0-9a-f]{64}$/;
const TEMP_PREFIX = 'dino-content-bundle-';
const BUNDLE_FILE = 'private-repo.bundle';
const IF_NONE_MATCH_ANY = '*';

export function assertCommit(commit) {
    if (!COMMIT_PATTERN.test(commit ?? '')) throw new Error(`a full 40-character commit id is needed, found "${String(commit).slice(0, 60)}"`);
    return commit;
}

export function bundleEntryKey(commit) {
    return `${BUNDLE_PREFIX}${assertCommit(commit)}.json`;
}

/** The entry's text: two-space JSON, LF, final newline. */
export function buildBundleEntry({ commit, textIndex, sha256, size }) {
    assertCommit(commit);
    if (!SHA256_PATTERN.test(sha256) || !SHA256_PATTERN.test(textIndex) || !Number.isInteger(size) || size <= 0) throw new Error('bundle entry: bad fingerprint or size');
    return `${JSON.stringify({ version: BUNDLE_ENTRY_VERSION, commit, textIndex, sha256, size }, null, 2)}\n`;
}

export function parseBundleEntry(text) {
    const entry = JSON.parse(text);
    if (entry.version !== BUNDLE_ENTRY_VERSION) throw new Error('unsupported bundle entry');
    buildBundleEntry(entry);
    return { commit: entry.commit, textIndex: entry.textIndex, sha256: entry.sha256, size: entry.size };
}

/** Throws unless the mirror is complete and the commit is held by at least one ref (a bundle holds refs, not loose commits). */
export function assertBundleable(mirror, commit) {
    if (gitOut(mirror, ['rev-parse', '--is-shallow-repository']) === 'true') throw new Error('the mirror clone is shallow: a bundle of it would miss history');
    if (!gitSucceeds(mirror, ['cat-file', '-e', `${commit}^{commit}`])) throw new Error(`commit ${commit} is not in the private repo`);
    if (gitOut(mirror, ['for-each-ref', '--count=1', '--contains', commit]) === '') throw new Error(`no branch or tag of the private repo holds commit ${commit}, so a bundle would not contain it`);
}

/** Mirror-clones `repoUrl` into `folder`, bundles every ref and verifies the file. Returns `{ file, textIndex }` (the index computed from the clone). */
export async function makeBundle(repoUrl, commit, folder) {
    const mirror = join(folder, 'mirror.git');
    gitOut(process.cwd(), ['clone', '--mirror', '-q', repoUrl, mirror]);
    assertBundleable(mirror, commit);
    const file = join(folder, BUNDLE_FILE);
    gitOut(mirror, ['bundle', 'create', '-q', file, '--all']);
    gitOut(mirror, ['bundle', 'verify', '-q', file]);
    return { file, textIndex: (await publishText(null, mirror, commit, { dryRun: true })).textIndex };
}

async function putEntry(client, key, entry) {
    const result = await client.put(key, Buffer.from(buildBundleEntry(entry)), { ifNoneMatch: IF_NONE_MATCH_ANY });
    console.log(result === 'created' ? `bundle entry ${key} written` : `bundle entry ${key} appeared meanwhile and was left alone`);
}

/**
 * Stores the bundle of the private repo for `commit` (see the file comment). `textIndex` is the commit's text index when the
 * caller knows it, else it is computed from the clone. `dryRun` makes and verifies the bundle and writes nothing, not even a read of the bucket.
 * Returns `{ made, key, sha256?, size? }`.
 */
export async function storeBundle(client, { repoUrl = PRIVATE_REPO_URL, commit, textIndex = null, dryRun = false }) {
    const key = bundleEntryKey(commit);
    if (!dryRun && (await client.head(key))) {
        console.log(`bundle entry ${key} is already in the bucket: no bundle made`);
        return { made: false, key };
    }
    const folder = mkdtempSync(join(tmpdir(), TEMP_PREFIX));
    try {
        const made = await makeBundle(repoUrl, commit, folder);
        const bytes = readFileSync(made.file);
        const entry = { commit, textIndex: textIndex ?? made.textIndex, sha256: sha256Hex(bytes), size: bytes.length };
        console.log(`${dryRun ? 'dry run: ' : ''}bundle of the private repo: ${entry.size} bytes, fingerprint ${entry.sha256}`);
        if (!dryRun) await storeFiles(client, key, entry, bytes);
        return { made: true, key, sha256: entry.sha256, size: entry.size };
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
}

async function storeFiles(client, key, entry, bytes) {
    const outcome = await ensureUploaded(client, { path: BUNDLE_FILE, sha256: entry.sha256, size: entry.size }, () => bytes);
    console.log(`bundle ${outcome} under its fingerprint`);
    await putEntry(client, key, entry);
}

/** The lock's commit and text index; with `--commit` the lock file is optional (a missing one only means "compute the index"). */
function lockOf(options) {
    const file = lockFileOf(options);
    if (options.values.commit && !existsSync(file)) return { commit: null, textIndex: null };
    return readLockFull(file);
}

/** `deps.client` is for tests; the real run builds the write client of the source bucket. */
export async function runBundle(options, deps = {}) {
    const dryRun = options.flags.has('dry-run');
    const lock = lockOf(options);
    const commit = options.values.commit ?? lock.commit;
    const client = dryRun ? null : deps.client ?? await createR2Client(process.env);
    return storeBundle(client, { repoUrl: options.values['repo-url'] ?? PRIVATE_REPO_URL, commit, textIndex: commit === lock.commit ? lock.textIndex : null, dryRun });
}
