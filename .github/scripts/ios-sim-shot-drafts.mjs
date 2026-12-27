// Slice 633 item 13: dinoreader-ios-sim.yml deletes its own old screenshot drafts (`ios-sim-shots-dino-<run>-<attempt>`).
// Only a draft, only that prefix, only older than 7 days, never this run's own. Any failure is a warning: the clean-up never fails the run.
import { execFileSync } from 'node:child_process';

export const DRAFT_PREFIX = 'ios-sim-shots-dino-';
export const MAX_AGE_MS = 7 * 24 * 60 * 60 * 1000;

/** The releases to delete: drafts with the prefix, created strictly more than 7 days before `now`, not of run `currentRunId`. A missing or unreadable date keeps the release. */
export function selectOldDrafts(releases, now, currentRunId = '') {
    return releases.filter((release) => isOldDraft(release, now, String(currentRunId)));
}

function isOldDraft(release, now, currentRunId) {
    if (release?.draft !== true || typeof release.tag_name !== 'string') return false;
    if (!release.tag_name.startsWith(DRAFT_PREFIX)) return false;
    if (currentRunId && release.tag_name.startsWith(`${DRAFT_PREFIX}${currentRunId}-`)) return false;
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
        for (const release of old) {
            gh(['-X', 'DELETE', `repos/${repo}/releases/${release.id}`]);
            console.log(`deleted old screenshot draft ${release.tag_name} (created ${release.created_at})`);
        }
        console.log(`old screenshot drafts deleted: ${old.length}`);
    } catch (error) {
        console.log(`::warning::could not clean up old screenshot drafts: ${String(error?.message ?? error).split('\n')[0]}`);
    }
}

if (process.argv[1] && import.meta.url === new URL(`file://${process.argv[1]}`).href) main();
