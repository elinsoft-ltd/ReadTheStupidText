/**
 * Slice 675 part B: `content.lock`, the one line at the public repo root that names the private repo commit the
 * code is built and tested against.
 */

import { existsSync, readFileSync, writeFileSync } from 'node:fs';

export const LOCK_NAME = 'content.lock';
const COMMIT_PATTERN = /^[0-9a-f]{40}$/;

export function parseLock(text) {
    const commit = text.trim();
    if (!COMMIT_PATTERN.test(commit)) throw new Error(`${LOCK_NAME} must hold one full 40-character commit id, found "${commit.slice(0, 60)}"`);
    return commit;
}

export function readLock(file) {
    if (!existsSync(file)) throw new Error(`${file} does not exist (pass --commit <sha> or --lock <file>)`);
    return parseLock(readFileSync(file, 'utf8'));
}

export function writeLock(file, commit) {
    writeFileSync(file, `${parseLock(commit)}\n`);
}
