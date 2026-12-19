#!/usr/bin/env node
// Slice 675 part D (review #2): the Dino books live in the private content store, never in this repo. A tracked file under
// content/dino means books reached this repo outside the store, so the pin (content.lock) may be stale: a build from the pin would
// delist or roll back live books. This check fails when `git ls-files -- content/dino` is not empty.
//
// Usage: node check-no-tracked-books.mjs [<repo dir>]   (default: the current folder)
// Exit 0 when nothing is tracked, 1 (message and the first files) when something is, 2 on a git error.
import { execFileSync } from 'node:child_process';
import { pathToFileURL } from 'node:url';

export const BOOKS_FOLDER = 'content/dino';
const MAX_SHOWN = 5;

export const TRACKED_BOOKS_MESSAGE = 'The books live in the private content store, not in this repository: push them with `node tools/dino/content/content.mjs push --dir content/dino` and change content.lock, and take content/dino out of this change.';

/** The tracked paths under content/dino of the repository in `cwd`. */
export function trackedBookFiles(cwd = process.cwd()) {
    const out = execFileSync('git', ['ls-files', '-z', '--', BOOKS_FOLDER], { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });
    return out.split('\0').filter(Boolean);
}

/** The lines the check prints for a list of tracked paths (empty list: no lines). */
export function reportLines(files) {
    if (files.length === 0) return [];
    const shown = files.slice(0, MAX_SHOWN).map((file) => `  ${file}`);
    const more = files.length > MAX_SHOWN ? [`  ... and ${files.length - MAX_SHOWN} more`] : [];
    return [`${files.length} file(s) under ${BOOKS_FOLDER} are tracked by git. ${TRACKED_BOOKS_MESSAGE}`, ...shown, ...more];
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    try {
        const lines = reportLines(trackedBookFiles(process.argv[2] ?? process.cwd()));
        if (lines.length > 0) process.stdout.write(`::error::${lines[0]}\n${lines.slice(1).join('\n')}\n`);
        process.exit(lines.length > 0 ? 1 : 0);
    } catch (error) {
        process.stderr.write(`check-no-tracked-books: ${error.message}\n`);
        process.exit(2);
    }
}
