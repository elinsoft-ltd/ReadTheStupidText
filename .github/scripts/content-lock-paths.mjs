#!/usr/bin/env node
/**
 * Slice 675 part C3: a pull request that changes only `content.lock` (the pin of the private Dino content store) is a content change, but the
 * file name says nothing about which books or files moved. `content.mjs changed --base <ref>` reads that from the two text indexes (paths only,
 * never content); this file turns its answer into the plain changed-file list the path rules already understand, so every rule that reads
 * `content/dino/...` paths (the picture-only rule of tools-selftests.yml, check-audio-record.mjs) decides from the changed paths, not from
 * the lock's name.
 *
 * CLI: `node .github/scripts/content-lock-paths.mjs <base-ref>` prints the changed content paths, one per line. When the answer is unknown
 * (the base has no two-line lock, the read key is missing, the store is unreachable) it prints the one line `content/dino/` ("everything
 * changed": a prefix, never a real file), so a caller fails safe by running more, never less. Needs `npm ci` in tools/dino/content and the
 * read-only key in the environment (a pull request from a fork has none, so it gets the fail-safe line).
 */

import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

export const LOCK_FILE = 'content.lock';
/** Prints in place of a path list when what moved is unknown; matches every `content/dino/` rule. */
export const EVERYTHING = 'content/dino/';
const EXIT_NO_BASE = 3;
const DELETED = 'deleted';
/** Output limit of a child process whose output grows with the number of book files (spawnSync's default is 1 MiB: past it status is null). */
export const CHILD_MAX_BUFFER_BYTES = 256 * 1024 * 1024;
const TOOL = fileURLToPath(new URL('../../tools/dino/content/content.mjs', import.meta.url));

/** Pure: `[{ status, path }]` from the `<status><TAB><path>` lines `content.mjs changed` prints. */
export function parseChanged(text) {
    return text.split('\n').map((line) => line.trim()).filter(Boolean).map((line) => {
        const [status, path] = line.split('\t');
        return { status, path };
    });
}

/** Pure: the changed files with `content.lock` replaced by the content paths it moved (`changes` null = unknown, which becomes EVERYTHING). */
export function expandLockChange(files, changes) {
    if (!files.includes(LOCK_FILE)) return files;
    const rest = files.filter((file) => file !== LOCK_FILE);
    const moved = changes === null ? [EVERYTHING] : changes.map((change) => change.path);
    return [...new Set([...rest, ...moved])];
}

/** Pure: the paths still on disk after the pin change (a deleted path has no file to check). */
export function presentPaths(changes) {
    return changes.filter((change) => change.status !== DELETED).map((change) => change.path);
}

/** The changes between the lock at `base` and the lock on disk; null when unknown (exit 3, no key, no network). `run` is for tests. */
export function readChanges(base, run = spawnSync) {
    const result = run(process.execPath, [TOOL, 'changed', '--base', base], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'inherit'], maxBuffer: CHILD_MAX_BUFFER_BYTES });
    if (result.status === EXIT_NO_BASE) return null;
    if (result.status !== 0) {
        const why = result.error ? `could not run (${result.error.code ?? result.error.message})` : `exited ${result.status}`;
        console.error(`content-lock-paths: content.mjs changed ${why}; treating every content path as changed`);
        return null;
    }
    return parseChanged(result.stdout);
}

function main(argv) {
    if (!argv[0]) {
        console.error('usage: content-lock-paths.mjs <base-ref>');
        return 2;
    }
    const changes = readChanges(argv[0]);
    console.log((changes === null ? [EVERYTHING] : changes.map((change) => change.path)).join('\n'));
    return 0;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
