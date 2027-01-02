// Slice 409: a pull request that changes a Dino audio pack's clips must also change that language's listening track and the book's audio-cast.json record,
// or the clips would differ from the committed record and dino-store.yml would hold the book back after the merge (`<book>/record`). File names only: no LFS pull.
// Usage: node .github/scripts/check-audio-record.mjs <base-sha> [<head>]   (exit 1 and the fixing command when a language is missing its track or record)
import { execFileSync, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { CHILD_MAX_BUFFER_BYTES, LOCK_FILE, presentPaths, readChanges } from './content-lock-paths.mjs';

const CLIP_FILE = /^content\/dino\/([^/]+)\/audio\/([^/]+)\/([^/]+)$/;
const TRACK_NAME = /^listen-([^/]+)-v\d+(?:-t\d+)?\.m4a$/;
const RECORD_FILE = 'audio-cast.json';
/** `content.mjs changed` exit code for "the base has no usable earlier lock" (changed.mjs EXIT_NO_BASE); every other non-zero exit is a failure. */
const NO_BASE_STATUS = 3;

/** Pure: the `{ book, language, missing }` entries for each pack whose clips changed without its track and/or the book's record. */
export function missingRecords(changedFiles) {
    const files = new Set(changedFiles);
    const clipsChanged = new Map();
    const trackChanged = new Set();
    for (const file of files) {
        const match = CLIP_FILE.exec(file);
        if (!match) continue;
        const [, book, language, name] = match;
        const key = `${book}/${language}`;
        if (TRACK_NAME.test(name)) trackChanged.add(key);
        else clipsChanged.set(key, { book, language });
    }
    return [...clipsChanged].flatMap(([key, { book, language }]) => {
        const missing = [];
        if (!trackChanged.has(key)) missing.push(`listen-${language}-v*.m4a`);
        if (!files.has(`content/dino/${book}/${RECORD_FILE}`)) missing.push(`${book}/${RECORD_FILE}`);
        return missing.length ? [{ book, language, missing }] : [];
    });
}

/** Slice 840 C (`--books`): the books whose sound or pack record this change moves; only their packs are built after the merge, so only their records must be exact. */
export function soundBooks(changedFiles) {
    return [...new Set(changedFiles.flatMap((file) => /^content\/dino\/([^/]+)\/(?:audio\/|audio-cast\.json$)/.exec(file)?.[1] ?? []))].sort();
}

/** The message naming the book,the language and the command that fixes it. */
export function describe({ book, language, missing }) {
    return `${book} [${language}]: clips changed but this pull request does not change ${missing.join(' and ')}; run on the PC: dotnet run --project tools/dino/DinoReader.BookBuilder -- build-listen-all ${book} (needs ffmpeg and the book's clips pulled), then commit the result.`;
}

/** The git arguments that list the changed files. Deleted files are left out (--diff-filter=ACMR): a pack's hash covers only the clips its manifest names, so removing an orphan changes neither the track nor the record;
 *  a removed used clip still fails after merge in dino-store.yml as `<book>/record`. */
export function diffArgs(base, head) {
    return ['diff', '--name-only', '--diff-filter=ACMR', base, head];
}

/** Thrown when the moved paths of a pin change could not be read (a failure, not "there was no earlier index"). */
export class LockUnreadableError extends Error {}

/**
 * Slice 675 part C3: a pin change (`content.lock`) stands for the content paths it moved; they are read from the two text indexes.
 * `readMoved()` returns the changes, null when the base has no earlier two-line lock (the first pin: nothing to compare, a notice and the
 * post-merge `<book>/record` check stay), or throws `LockUnreadableError` (no read key, store unreachable, tool crash). A failure to read must not read as
 * "nothing changed", so the check fails: "everything changed" cannot be used here (a prefix names no clip, so it would pass), and failing is safe because a
 * correct pull request that moves the pin has the key and an earlier lock.
 */
export function withLockPaths(changed, readMoved) {
    if (!changed.includes(LOCK_FILE)) return changed;
    const changes = readMoved();
    if (changes === null) console.log('::notice::content.lock changed but the base has no earlier two-line lock to compare with: the audio record check has nothing to compare (dino-store.yml still checks the record after the merge).');
    return [...changed.filter((file) => file !== LOCK_FILE), ...(changes === null ? [] : presentPaths(changes))];
}

/** The moved paths of the pin change: `readChanges`, but an unreadable answer (any exit but 0 and 3) throws instead of reading as null. `run` is for tests. */
export function readMovedPaths(base, run = spawnSync) {
    let status = null;
    let error = null;
    const changes = readChanges(base, (...args) => {
        const result = run(...args);
        status = result.status;
        error = result.error ?? null;
        return result;
    });
    const how = error ? `could not run: ${error.code ?? error.message}` : `exited ${status}`;
    if (changes === null && status !== NO_BASE_STATUS) throw new LockUnreadableError(`content.lock changed but the clip paths it moved could not be read (content.mjs changed ${how}: no read key for the content store, store unreachable or a tool error); the audio record check cannot tell whether the clips changed without their track and record, so it fails. Run it from a pull request of this repository (it has the read key), or see the lines above.`);
    return changes;
}

function main(base, head = 'HEAD', books = false) {
    let changed;
    try {
        changed = withLockPaths(execFileSync('git', diffArgs(base, head), { encoding: 'utf8', maxBuffer: CHILD_MAX_BUFFER_BYTES }).split('\n').filter(Boolean), () => readMovedPaths(base));
    } catch (error) {
        if (!(error instanceof LockUnreadableError)) throw error;
        console.error(`::error::${error.message}`);
        return 1;
    }
    if (books) {
        console.log(soundBooks(changed).join(' '));
        return 0;
    }
    const problems = missingRecords(changed);
    for (const problem of problems) console.error(`::error::${describe(problem)}`);
    return problems.length === 0 ? 0 : 1;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    const books = process.argv[2] === '--books';
    const [base, head] = process.argv.slice(books ? 3 : 2);
    if (!base) {
        console.error('usage: check-audio-record.mjs [--books] <base-sha> [<head>]');
        process.exit(2);
    }
    process.exit(main(base, head, books));
}
