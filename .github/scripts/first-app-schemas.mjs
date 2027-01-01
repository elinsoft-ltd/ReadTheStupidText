#!/usr/bin/env node
// Slice 806 A5: which app version first had each reader schema. The release job calls this once a release is OUT (released == 'true'): it reads the live file
// `dinoreader/reader-schemas/first-apps.json` of the downloads bucket ({ "<schema>": "<first app version>" }), adds this release's schema with this release's
// version only when that schema has no entry yet (the first app of a schema is never moved), and writes the file back. The Worker reads the file to know which schemas the
// apps' minimum versions still need (worker/book-editions.ts; decisions 5 and 13: a missing or unreadable file makes every older schema needed, so nothing is lost).
//
// It only ADDS entries, never removes or moves one, and never fails a release: any problem is one `::warning::` line and exit 0. Every release first adds each missing entry of `SEED`
// (the four of the slice's "Found", so no seed step and no owner step), and only then this release's schema if it is still missing: a schema that SEED knows keeps its real first app.
// This script never runs a workflow and writes a bucket only without `--dry-run`.
//
// Usage: node first-app-schemas.mjs --version <x.y.z> [--schema-file <ReaderSchema.cs>] [--released true|false] [--dry-run]
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { SCHEMA_FILE, versionIn } from './check-schema-packs.mjs';
import { BUCKET_NAME, publishedStateFrom, wranglerCommand } from './r2-wrangler.mjs';

export const FIRST_APPS_KEY = 'dinoreader/reader-schemas/first-apps.json';
/** What the slice's "Found" says (read from the tags on 2027-01-01): every release adds the missing ones. */
export const SEED = { 1: '1.139.7', 2: '1.149.11', 3: '1.152.0', 4: '1.152.6' };
const VERSION = /^\d{1,6}\.\d{1,6}\.\d{1,6}$/;

/** Pure: the file's parsed text as a `{ schema: version }` object, or null when it is not one (an unreadable file is never overwritten from a guess). */
export function parseFirstApps(text) {
    let raw;
    try {
        raw = JSON.parse(text);
    } catch {
        return null;
    }
    if (typeof raw !== 'object' || raw === null || Array.isArray(raw)) return null;
    return Object.fromEntries(Object.entries(raw).filter(([schema, version]) => /^[1-9]\d?$/.test(schema) && VERSION.test(String(version))));
}

/** Pure: the file with `schema` added at `version` when it has no entry; the same object when it has one. */
export function withFirstApp(entries, schema, version) {
    return entries[schema] === undefined ? { ...entries, [schema]: version } : entries;
}

/**
 * The whole step, with the bucket and the release state injected. `readLive()` gives the file's text or null when it does not exist yet (and throws when it cannot be read);
 * `writeLive(text)` puts it. Returns what it did: `skipped` (no release out), `unreadable` (nothing written), `unchanged`, or `written`.
 */
export function recordFirstApp({ schema, version, released, readLive, writeLive }) {
    if (!released) return 'skipped';
    if (!Number.isInteger(schema) || schema < 1 || !VERSION.test(version)) return 'unreadable';
    let live;
    try {
        live = readLive();
    } catch {
        return 'unreadable';
    }
    const entries = live === null ? {} : parseFirstApps(live);
    if (entries === null) return 'unreadable';
    const known = Object.entries(SEED).reduce((all, [s, v]) => withFirstApp(all, Number(s), v), entries);
    const next = withFirstApp(known, schema, version);
    if (next === entries && live !== null) return 'unchanged';
    writeLive(`${JSON.stringify(next, null, 2)}\n`);
    return 'written';
}

function wrangler(args) {
    const { command, args: commandArgs } = wranglerCommand(args);
    return spawnSync(command, commandArgs, { encoding: 'utf8', env: process.env, maxBuffer: 1024 * 1024 });
}

function bucketIo(folder) {
    const file = join(folder, 'first-apps.json');
    return {
        readLive: () => {
            const result = wrangler(['r2', 'object', 'get', `${BUCKET_NAME}/${FIRST_APPS_KEY}`, '--remote', '--file', file]);
            if (result.error) throw result.error;
            return publishedStateFrom({ status: result.status, output: `${result.stdout}${result.stderr}` }) ? readFileSync(file, 'utf8') : null;
        },
        writeLive: (text) => {
            writeFileSync(file, text);
            const result = wrangler(['r2', 'object', 'put', `${BUCKET_NAME}/${FIRST_APPS_KEY}`, '--file', file, '--remote', '--content-type', 'application/json']);
            if (result.error || result.status !== 0) throw new Error(`wrangler put exited ${result.status}`);
        },
    };
}

function valueOf(args, flag, fallback = null) {
    const at = args.indexOf(flag);
    return at === -1 ? fallback : args[at + 1];
}

function main(args) {
    const dryRun = args.includes('--dry-run');
    const folder = mkdtempSync(join(tmpdir(), 'first-apps-'));
    try {
        const schema = versionIn(readFileSync(valueOf(args, '--schema-file', SCHEMA_FILE), 'utf8'));
        const io = bucketIo(folder);
        const result = recordFirstApp({
            schema, version: valueOf(args, '--version', ''), released: valueOf(args, '--released', 'true') === 'true',
            readLive: io.readLive, writeLive: dryRun ? (text) => console.log(`dry run, would write ${FIRST_APPS_KEY}:\n${text}`) : io.writeLive,
        });
        console.log(`first-app-schemas: ${result}`);
        if (result === 'unreadable') console.log('::warning::first-app-schemas: the live file or the version could not be read; nothing was written and the Worker counts every older schema as needed.');
    } catch (error) {
        console.log(`::warning::first-app-schemas: ${error instanceof Error ? error.message : String(error)}; nothing was written.`);
    } finally {
        rmSync(folder, { recursive: true, force: true });
    }
    return 0; // never fails a release
}

if (isEntryPoint(import.meta.url)) process.exit(main(process.argv.slice(2)));
