/**
 * Slice 675 part E: `content.mjs backup [--dry-run] [--lock <file>] [--summary <file>]`, the weekly second copy.
 *
 * Lists `sha256/` and `bundle/` in the source bucket and in `dino-content-backup`, copies every object the backup lacks
 * (the bytes are read, checked against their key and size, and written with `If-None-Match: *`; 8 at a time, with the usual
 * read retry), lists both again and fails when an object of the source is missing in the backup or has another size, when the two
 * counts differ, or when the backup has no `bundle/<commit>.json` for the commit in `content.lock` (or not the bundle it names).
 * One object that fails does not stop the others: the run still ends with exit 1 and names it. A source with no object at all is
 * a failure, never "in step". Nothing here deletes. `--summary <file>` appends the counts as a markdown line (the Actions run summary).
 */

import { appendFileSync } from 'node:fs';

import { BACKUP_BUCKET_NAME, BUCKET_NAME, KEY_PREFIX, BUNDLE_PREFIX, keyOf, sha256FromKey, sha256Hex } from './layout.mjs';
import { bundleEntryKey, parseBundleEntry } from './bundle.mjs';
import { createClientFor } from './buckets.mjs';
import { createProgress, runPool } from './importer.mjs';
import { lockFileOf, readLockFull } from './lock.mjs';
import { getWithRetry } from './pull.mjs';

const COPY_CONCURRENCY = 8;
const MAX_PROBLEMS_SHOWN = 20;
const IF_NONE_MATCH_ANY = '*';

/** `Map<key, size>` of every object under `sha256/` and `bundle/`. */
export async function listAll(client) {
    const all = new Map();
    for (const prefix of [KEY_PREFIX, BUNDLE_PREFIX]) {
        for await (const { key, size } of client.list(prefix)) all.set(key, size);
    }
    return all;
}

/** `[key, size]` of every source object the backup does not hold at all (a held one with another size is a problem, not a copy). */
export function missingIn(sourceList, backupList) {
    return [...sourceList].filter(([key]) => !backupList.has(key));
}

async function copyOne(source, backup, key, size, sleep) {
    const bytes = await getWithRetry(source, key, sleep);
    if (bytes.length !== size) throw new Error(`${bytes.length} bytes read, ${size} listed`);
    if (key.startsWith(KEY_PREFIX) && sha256Hex(bytes) !== sha256FromKey(key)) throw new Error('the bytes do not hash to the key, so they were not copied');
    await backup.put(key, bytes, { ifNoneMatch: IF_NONE_MATCH_ANY });
}

/** Copies `missing` ([key, size] pairs); a failing object is collected and the rest go on. Returns `{ copied, failures }`. */
export async function copyMissing(source, backup, missing, { write, sleep } = {}) {
    const failures = [];
    let copied = 0;
    const tick = createProgress('backup', missing.length, write);
    await runPool(missing, COPY_CONCURRENCY, async ([key, size]) => {
        try {
            await copyOne(source, backup, key, size, sleep);
            copied += 1;
        } catch (error) {
            failures.push(`${key}: ${error.message}`);
        }
        tick(key);
    });
    return { copied, failures };
}

/** The source/backup comparison after the copy: every source object is in the backup with its size, and the counts are equal. */
export function compareLists(sourceList, backupList) {
    const problems = [];
    for (const [key, size] of sourceList) {
        if (!backupList.has(key)) problems.push(`missing in the backup: ${key}`);
        else if (backupList.get(key) !== size) problems.push(`${key} has ${backupList.get(key)} bytes in the backup, ${size} in the source`);
    }
    if (sourceList.size !== backupList.size) problems.push(`the object counts differ: source ${sourceList.size}, backup ${backupList.size}`);
    return problems;
}

/** The backup must hold `bundle/<commit>.json` for the lock's commit and the bundle that entry names. */
export async function checkBundleOf(backup, backupList, commit, sleep) {
    const key = bundleEntryKey(commit);
    if (!backupList.has(key)) return [`the backup has no ${key} (run content.mjs bundle, then backup again)`];
    const entry = parseBundleEntry((await getWithRetry(backup, key, sleep)).toString('utf8'));
    const bundleKey = keyOf(entry.sha256);
    if (entry.commit !== commit) return [`${key} names commit ${entry.commit}`];
    return backupList.get(bundleKey) === entry.size ? [] : [`the backup does not hold the bundle ${bundleKey} named by ${key} with ${entry.size} bytes`];
}

function summaryLine(counts) {
    return `| ${BUCKET_NAME} | ${counts.source} objects |\n| ${BACKUP_BUCKET_NAME} | ${counts.backup} objects |\n| copied this run | ${counts.copied} |\n`;
}

function reportCounts(counts, options) {
    console.log(`source ${BUCKET_NAME}: ${counts.source} objects; backup ${BACKUP_BUCKET_NAME}: ${counts.backup} objects; copied ${counts.copied}`);
    if (options.values.summary) appendFileSync(options.values.summary, `### Dino content backup\n\n| bucket | count |\n| --- | --- |\n${summaryLine(counts)}\n`);
}

/** `deps.source`, `deps.backup` (bucket clients) and `deps.sleep` are for tests; the real run builds the clients. */
export async function runBackup(options, deps = {}, write) {
    const dry = options.flags.has('dry-run');
    const lock = readLockFull(lockFileOf(options));
    const source = deps.source ?? await createClientFor(BUCKET_NAME);
    const backup = deps.backup ?? await createClientFor(BACKUP_BUCKET_NAME);
    const before = { source: await listAll(source), backup: await listAll(backup) };
    if (before.source.size === 0) throw new Error(`the source bucket ${BUCKET_NAME} lists 0 objects: that is a failure, never "in step"`);
    const missing = missingIn(before.source, before.backup);
    if (dry) return console.log(`dry run: source ${before.source.size} objects, backup ${before.backup.size}, ${missing.length} to copy`);
    const { copied, failures } = await copyMissing(source, backup, missing, { write, sleep: deps.sleep });
    const after = { source: await listAll(source), backup: await listAll(backup) };
    const problems = [...failures, ...compareLists(after.source, after.backup), ...await checkBundleOf(backup, after.backup, lock.commit, deps.sleep)];
    const counts = { source: after.source.size, backup: after.backup.size, copied };
    reportCounts(counts, options);
    problems.slice(0, MAX_PROBLEMS_SHOWN).forEach((problem) => console.error(`PROBLEM ${problem}`));
    if (problems.length > MAX_PROBLEMS_SHOWN) console.error(`... and ${problems.length - MAX_PROBLEMS_SHOWN} more`);
    if (problems.length > 0) throw new Error(`${problems.length} problems: the backup is not a copy of the source`);
    return counts;
}
