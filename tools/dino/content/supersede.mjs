/**
 * Slice 696: a newer `content.mjs push` closes the older open content pull requests of the same slice.
 *
 * The slice id comes from `--slice`, else from the public repo's branch (`feat/s664e` and `feat/s664e-2` both give `664e`).
 * The pull request body carries one `Slice: <id>` line; only open pull requests of the private repo with exactly that line and
 * a lower number are closed, with the comment `Replaced by <url>`. Their branches stay. A failure is a warning, never an error.
 */

import { execFileSync } from 'node:child_process';

import { PRIVATE_REPO } from './layout.mjs';

const SLICE_ID = /^\d+[a-z]*$/;
const SLICE_BRANCH = /^feat\/s(\d+[a-z]*)(?:-\d+)?$/;

/** The slice id of a public branch name, or null. */
export function sliceIdOfBranch(branch) {
    return SLICE_BRANCH.exec(branch ?? '')?.[1] ?? null;
}

/** `--slice` wins, else the branch; null when neither gives an id. A malformed `--slice` is refused. */
export function resolveSliceId(sliceOption, branch) {
    if (sliceOption === undefined) return sliceIdOfBranch(branch);
    if (!SLICE_ID.test(sliceOption)) throw new Error(`--slice must be a slice id such as 664 or 664e, not "${sliceOption}"`);
    return sliceOption;
}

export const sliceLine = (id) => `Slice: ${id}`;

/** The number at the end of a pull request address, or null. */
export function prNumberOf(url) {
    const match = /\/(\d+)\s*$/.exec(url);
    return match ? Number(match[1]) : null;
}

/** True when the body has the exact line `Slice: <id>` (so 664e never matches 664 or 664f). */
export function hasSliceLine(body, id) {
    return (body ?? '').split(/\r?\n/).some((line) => line.trim() === sliceLine(id));
}

/** The default `gh`: runs it and returns stdout. Tests pass their own. */
export function realGh(args) {
    return execFileSync('gh', args, { encoding: 'utf8' });
}

/** Open pull requests of the same slice that are older than `newNumber`: `[{ number, url }]`. */
export function olderOfSlice(openPrs, id, newNumber) {
    if (!Array.isArray(openPrs)) throw new Error('gh printed JSON that is not a list of pull requests');
    return openPrs
        .filter((pr) => pr && typeof pr.number === 'number' && typeof pr.url === 'string' && pr.number < newNumber && hasSliceLine(pr.body, id))
        .map((pr) => ({ number: pr.number, url: pr.url }));
}

const ANY_SLICE_LINE = /^Slice:/m;

/**
 * Makes sure the pull request at `url` carries `Slice: <id>` (an already-open one reused for the same branch may not). The rest of
 * the body stays byte for byte; a body with another slice's line is never changed. Returns true when the line is there, false
 * (after one warning) when it is not, so the caller closes nothing. Never throws.
 */
export function ensureSliceLine({ gh, id, url, repo = PRIVATE_REPO, warn = console.warn }) {
    try {
        const body = JSON.parse(gh(['pr', 'view', url, '--repo', repo, '--json', 'body'])).body;
        if (typeof body !== 'string') throw new Error('gh printed no pull request body');
        if (hasSliceLine(body, id)) return true;
        if (body.split(/\r?\n/).some((line) => ANY_SLICE_LINE.test(line.trim()))) {
            warn(`warning: ${url} carries another slice's Slice: line, so nothing is closed in favour of it (slice ${id})`);
            return false;
        }
        const gap = body === '' || body.endsWith('\n\n') ? '' : body.endsWith('\n') ? '\n' : '\n\n';
        gh(['pr', 'edit', url, '--repo', repo, '--body', `${body}${gap}${sliceLine(id)}\n`]);
        return true;
    } catch (error) {
        warn(`warning: could not add "${sliceLine(id)}" to ${url}, so nothing is closed in favour of it: ${error.message}`);
        return false;
    }
}

/**
 * Closes the older open pull requests of slice `id` once `newUrl` exists. Never throws: each failure prints one warning with the
 * address. Returns the closed addresses (Debug-useful: the caller logs them).
 */
export function closeOlderOfSlice({ gh, id, newUrl, repo = PRIVATE_REPO, warn = console.warn }) {
    const newNumber = prNumberOf(newUrl);
    if (!id || newNumber === null) return [];
    let older;
    try {
        older = olderOfSlice(JSON.parse(gh(['pr', 'list', '--repo', repo, '--state', 'open', '--limit', '100', '--json', 'number,url,body'])), id, newNumber);
    } catch (error) {
        warn(`warning: could not list open pull requests of ${repo} to close the older ones of slice ${id}: ${error.message}`);
        return [];
    }
    const closed = [];
    for (const pr of older) {
        try {
            gh(['pr', 'close', String(pr.number), '--repo', repo, '--comment', `Replaced by ${newUrl}`]);
            closed.push(pr.url);
        } catch (error) {
            warn(`warning: could not close ${pr.url} (replaced by ${newUrl}): ${error.message}`);
        }
    }
    return closed;
}
