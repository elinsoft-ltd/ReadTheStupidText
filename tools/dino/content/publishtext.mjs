/**
 * Slice 675 part C: `content.mjs publish-text [--commit <sha>] [--dir <clone>] [--lock <file>] [--dry-run]`.
 *
 * Stores the text files of a commit that is already in the private repo, and their text index, in the bucket, then writes
 * `content.lock` (the commit, then the index fingerprint). `push` does the same for its own commit; this is for a commit
 * pushed before part C. The commit defaults to the one in `content.lock`. Without `--dir` it clones the private repo into a
 * temporary folder (no checkout) and removes it afterwards. `--dry-run` hashes and prints the index fingerprint only.
 */

import { mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

import { LOCK_NAME, lockFileOf, readLock, writeLock } from './lock.mjs';
import { PRIVATE_REPO_URL, fetchCommit } from './pull.mjs';
import { assertCloneOf, gitSucceeds } from './repo.mjs';
import { createR2Client } from './store.mjs';
import { publishText } from './textindex.mjs';

const TEMP_PREFIX = 'dino-content-text-';
const COMMIT_PATTERN = /^[0-9a-f]{40}$/;

function repoFolder(options, repoUrl, commit) {
    if (options.values.dir) {
        const dir = resolve(options.values.dir);
        assertCloneOf(dir, repoUrl);
        if (!gitSucceeds(dir, ['cat-file', '-e', `${commit}^{commit}`])) fetchCommit(dir, repoUrl, commit, 'update');
        return { dir, cleanup: () => {} };
    }
    const temp = mkdtempSync(join(tmpdir(), TEMP_PREFIX));
    const dir = join(temp, 'repo');
    try {
        fetchCommit(dir, repoUrl, commit, 'clone');
    } catch (error) {
        rmSync(temp, { recursive: true, force: true });
        throw error;
    }
    return { dir, cleanup: () => rmSync(temp, { recursive: true, force: true }) };
}

/** `deps.client` is for tests; the real run builds the write client. */
export async function runPublishText(options, deps = {}, write) {
    const dry = options.flags.has('dry-run');
    const lockFile = lockFileOf(options);
    const commit = options.values.commit ?? readLock(lockFile);
    if (!COMMIT_PATTERN.test(commit)) throw new Error(`--commit must be a full 40-character commit id, found "${commit.slice(0, 60)}"`);
    const client = dry ? null : deps.client ?? await createR2Client(process.env);
    const { dir, cleanup } = repoFolder(options, options.values['repo-url'] ?? PRIVATE_REPO_URL, commit);
    try {
        const result = await publishText(client, dir, commit, { write, dryRun: dry });
        console.log(`${dry ? 'dry run: ' : ''}text of ${result.commit}: ${result.files} files, index ${result.textIndex}${result.counts ? ` (uploaded ${result.counts.uploaded}, already there ${result.counts.present})` : ''}`);
        if (dry) return result;
        writeLock(lockFile, result.commit, result.textIndex);
        console.log(`${lockFile} (${LOCK_NAME}) now names ${result.commit} and the text index`);
        return result;
    } finally {
        cleanup();
    }
}
