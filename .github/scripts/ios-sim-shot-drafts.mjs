// Slice 633 item 13: dinoreader-ios-sim.yml deletes its own old screenshot drafts (`ios-sim-shots-dino-<run>-<attempt>`).
// Slice 760 item 17: also the Duo store-shot drafts this workflow makes (`store-shots-dino-iphone-duo-<display>-<run>-<attempt>`), oldest first, and a time budget so a big backlog
// ends the step in time (the rest goes at the next run) instead of at the step's 3-minute limit.
// Only a draft, only those prefixes, only older than 7 days, never this run's own. Any failure is a warning: the clean-up never fails the run.
import { execFileSync } from 'node:child_process';

export const DRAFT_PREFIX = 'ios-sim-shots-dino-';
export const DRAFT_PREFIXES = [DRAFT_PREFIX, 'store-shots-dino-iphone-duo-'];
export const BUDGET_MS = 150 * 1000;
export const MAX_AGE_MS = 7 * 24 * 60 * 60 * 1000;

/** The releases to delete, oldest first: drafts with one of the prefixes, created strictly more than 7 days before `now`, not of run `currentRunId`. A missing or unreadable date keeps the release. */
export function selectOldDrafts(releases, now, currentRunId = '') {
    return releases.filter((release) => isOldDraft(release, now, String(currentRunId))).sort((a, b) => Date.parse(a.created_at) - Date.parse(b.created_at));
}

/** A draft tag ends in `-<run id>-<attempt>`. */
function isOfRun(tag, runId) {
    return new RegExp(`-${runId.replace(/[^0-9]/g, '')}-\\d+$`).test(tag);
}

function isOldDraft(release, now, currentRunId) {
    if (release?.draft !== true || typeof release.tag_name !== 'string') return false;
    if (!DRAFT_PREFIXES.some((prefix) => release.tag_name.startsWith(prefix))) return false;
    if (currentRunId && isOfRun(release.tag_name, currentRunId)) return false;
    const created = Date.parse(release.created_at ?? '');
    return Number.isFinite(created) && now - created > MAX_AGE_MS;
}

function gh(args) {
    return execFileSync('gh', ['api', ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
}

/** Every release of the repository, page by page (100 a page). */
export function listAllReleases(repo, fetchPage = (page) => JSON.parse(gh([`repos/${repo}/releases?per_page=100&page=${page}`]))) {
    const all = [];
    for (let page = 1; ; page++) {
        const batch = fetchPage(page);
        all.push(...batch);
        if (batch.length < 100) return all;
    }
}

function main() {
    const repo = process.env.GITHUB_REPOSITORY;
    try {
        const old = selectOldDrafts(listAllReleases(repo), Date.now(), process.env.GITHUB_RUN_ID);
        const started = Date.now();
        let deleted = 0;
        for (const release of old) {
            if (deleted > 0 && Date.now() - started > BUDGET_MS) break;
            gh(['-X', 'DELETE', `repos/${repo}/releases/${release.id}`]);
            deleted++;
            console.log(`deleted old screenshot draft ${release.tag_name} (created ${release.created_at})`);
        }
        console.log(`old screenshot drafts deleted: ${deleted} of ${old.length} due${deleted < old.length ? '; the rest goes at the next run (time budget)' : ''}`);
    } catch (error) {
        console.log(`::warning::could not clean up old screenshot drafts: ${String(error?.message ?? error).split('\n')[0]}`);
    }
}

if (process.argv[1] && import.meta.url === new URL(`file://${process.argv[1]}`).href) main();
