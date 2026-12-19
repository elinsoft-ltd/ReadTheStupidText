/**
 * Slice 675 part B and C: `content.lock`, at the public repo root. Line 1 is the private repo commit the code is built
 * and tested against; line 2 (part C) is the SHA-256 of that commit's text index in the bucket. A lock with only the
 * commit still parses (a PC pull works from it); the bucket route refuses it by name.
 */

import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

import { assertSha256 } from './layout.mjs';
import { gitOut } from './repo.mjs';

export const LOCK_NAME = 'content.lock';
const COMMIT_PATTERN = /^[0-9a-f]{40}$/;
const MAX_LOCK_LINES = 2;

/** `{ commit, textIndex }`; `textIndex` is null for a one-line lock. */
export function parseLockFull(text) {
    const lines = text.split('\n').map((line) => line.trim()).filter(Boolean);
    const commit = lines[0] ?? '';
    if (!COMMIT_PATTERN.test(commit)) throw new Error(`${LOCK_NAME} must hold one full 40-character commit id, found "${commit.slice(0, 60)}"`);
    if (lines.length > MAX_LOCK_LINES) throw new Error(`${LOCK_NAME} holds ${lines.length} lines, expected the commit and the text index fingerprint`);
    return { commit, textIndex: lines.length === MAX_LOCK_LINES ? assertSha256(lines[1]) : null };
}

export function parseLock(text) {
    return parseLockFull(text).commit;
}

export function readLockFull(file) {
    if (!existsSync(file)) throw new Error(`${file} does not exist (pass --commit <sha> or --lock <file>)`);
    return parseLockFull(readFileSync(file, 'utf8'));
}

export function readLock(file) {
    return readLockFull(file).commit;
}

/** Writes the commit, and the text index fingerprint on a second line when given. */
export function writeLock(file, commit, textIndex = null) {
    const lines = [parseLock(commit), ...(textIndex ? [assertSha256(textIndex)] : [])];
    writeFileSync(file, `${lines.join('\n')}\n`);
}

/** `--lock <file>`, else `content.lock` at the top of the repo around the current folder. */
export function lockFileOf(options) {
    return options.values.lock ? resolve(options.values.lock) : join(gitOut(process.cwd(), ['rev-parse', '--show-toplevel']), LOCK_NAME);
}
