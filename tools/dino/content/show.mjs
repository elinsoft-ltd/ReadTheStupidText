/**
 * Slice 675 part D: `content.mjs show --base <ref> --path <book>/<file>`.
 *
 * Prints one text file (a `book.json`) as it was in the private commit that `content.lock` names at `<ref>` of this repo,
 * read from the bucket's text index with the read-only key. It is for a job with no clone of the private repo (CI on the
 * bucket route), so the book builder can still compare a book's version with the one on `main`.
 *
 * Exit 0: the file is on stdout. Exit 3 (`EXIT_NO_BASE`): the base has no lock, or one with no text index. Exit 4
 * (`EXIT_NOT_IN_BASE`): the commit has no such file (a new book). Any other problem is a plain error (exit 1).
 */

import { baseLockAt, EXIT_NO_BASE } from './changed.mjs';
import { assertSafeRelPath } from './pull.mjs';
import { assertStorePackages, createR2Client } from './store.mjs';
import { fetchVerified, loadTextIndex } from './textindex.mjs';

export const EXIT_NOT_IN_BASE = 4;

export class NotInBaseError extends Error {
    constructor(message) {
        super(message);
        this.exitCode = EXIT_NOT_IN_BASE;
    }
}

export { EXIT_NO_BASE };

/** `deps.client`, `deps.cwd` and `deps.out` (receives the bytes) are for tests. */
export async function runShow(options, deps = {}) {
    if (!options.values.base || !options.values.path) throw new Error('show needs --base <ref> and --path <book>/<file>');
    const path = options.values.path;
    assertSafeRelPath(path);
    const lock = baseLockAt(deps.cwd ?? process.cwd(), options.values.base);
    if (!deps.client) assertStorePackages(); // after the base lock (exit 3 needs no packages) and just before the real client
    const client = deps.client ?? await createR2Client(process.env, undefined, { readOnly: true });
    const index = await loadTextIndex(client, lock.textIndex, lock.commit, deps.sleep);
    const entry = index.files.find((file) => file.path === path);
    if (!entry) throw new NotInBaseError(`${path} is not in the content at ${options.values.base} (commit ${lock.commit.slice(0, 12)})`);
    const bytes = await fetchVerified(client, entry, deps.sleep);
    (deps.out ?? ((data) => process.stdout.write(data)))(bytes);
    return bytes;
}
