// Slice 605: closed testing (Play track `alpha`) catches up with internal testing once a day (owner, 2026-12-26).
// Reads the `internal` and `alpha` tracks; when internal's newest versionCode is ahead of alpha's, sets alpha to the same
// release (status `completed`, newer drafts and halted releases kept) and commits with ERROR_IF_IN_REVIEW. A staged or halted alpha is
// never written over. If Play refuses because changes are in review, the edit is deleted and the run ends red (closed testing
// waits for the next daily run). Writes only `alpha`; never production or beta.
// Usage: node play-alpha-catch-up.mjs <packageName>. Env: PLAY_SERVICE_ACCOUNT_JSON.
import { appendFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';
import { PlayApiError, call, getToken, isInReviewError, parseAccount } from './play-upload.mjs';

const API = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications';
export const READ_TRACK = 'internal';
export const WRITE_TRACK = 'alpha';

// The newest release on a track body (by highest versionCode), or undefined when the track has none.
export function newestRelease(trackBody) {
    const releases = (trackBody?.releases ?? []).filter((r) => (r.versionCodes ?? []).length);
    const top = (r) => Math.max(...r.versionCodes.map(Number));
    return releases.reduce((best, r) => (!best || top(r) > top(best) ? r : best), undefined);
}

export function highestCode(release) {
    return release ? Math.max(...release.versionCodes.map(Number)) : 0;
}

const withStatus = (body, ...statuses) => ({ releases: (body?.releases ?? []).filter((r) => statuses.includes(r.status)) });
const sharesCode = (release, codes) => (release.versionCodes ?? []).some((code) => codes.includes(code));

// Pure decision: 'internal-empty' | 'no-source' | 'up-to-date' | 'alpha-staged' | 'alpha-halted' | 'catch-up'.
// Only a `completed` internal release is a source: a draft, inProgress or halted one must never be rolled out to closed testers.
// On alpha only `completed` and `inProgress` releases reach testers, so only they count as up to date (Slice 621).
export function decide(internalBody, alphaBody) {
    if (!newestRelease(internalBody)) return { action: 'internal-empty' };
    const internal = newestRelease(withStatus(internalBody, 'completed'));
    if (!internal) return { action: 'no-source' };
    const serving = newestRelease(withStatus(alphaBody, 'completed', 'inProgress'));
    if (highestCode(internal) <= highestCode(serving)) return { action: 'up-to-date' };
    // A staged rollout or a halt is the owner's doing: writing over either would end it.
    if (withStatus(alphaBody, 'inProgress').releases.length) return { action: 'alpha-staged', release: internal };
    if (withStatus(alphaBody, 'halted').releases.some((r) => sharesCode(r, internal.versionCodes))) return { action: 'alpha-halted', release: internal };
    // The PUT replaces the whole track, so each draft and halted release newer than the copied build goes back as it was
    // read. An older one is superseded by it and is left out, so it cannot get the PUT refused. One with no versionCodes
    // (a draft may have none) cannot be compared, so it goes back too.
    const keep = withStatus(alphaBody, 'draft', 'halted').releases
        .filter((r) => !sharesCode(r, internal.versionCodes) && (!(r.versionCodes ?? []).length || highestCode(r) > highestCode(internal)));
    return { action: 'catch-up', release: internal, keep };
}

// An edit the Play API no longer accepts because another edit committed first (HTTP 409, or 400 "obsolete").
export function isEditConflict(err) {
    if (!(err instanceof PlayApiError)) return false;
    return err.status === 409 || (err.status === 400 && /obsolete/i.test(JSON.stringify(err.body)));
}

async function readTrack(fetchFn, editUrl, track, token) {
    try {
        return await call(fetchFn, `${editUrl}/tracks/${track}`, {}, token);
    } catch (err) {
        if (err instanceof PlayApiError && err.status === 404) return {};
        throw err;
    }
}

async function dropEdit(fetchFn, editUrl, token, log) {
    try {
        await call(fetchFn, editUrl, { method: 'DELETE' }, token);
    } catch (err) {
        log(`warning: could not delete the edit (it expires by itself): ${err.message}`);
    }
}

// Returns { outcome: 'caught-up' | 'in-review' | 'edit-conflict' | a decide() action, versionCode? }. Other errors are thrown.
// An edit conflict is tried once more at once, on a new edit.
export async function catchUp(options) {
    const first = await catchUpOnce(options);
    return first.outcome === 'edit-conflict' ? catchUpOnce(options) : first;
}

async function catchUpOnce({ packageName, token, fetchFn = fetch, log = () => {} }) {
    const base = `${API}/${packageName}/edits`;
    const edit = await call(fetchFn, base, { method: 'POST' }, token);
    const editUrl = `${base}/${edit.id}`;
    const internalBody = await readTrack(fetchFn, editUrl, READ_TRACK, token);
    const alphaBody = await readTrack(fetchFn, editUrl, WRITE_TRACK, token);
    const decision = decide(internalBody, alphaBody);
    if (decision.action !== 'catch-up') {
        await dropEdit(fetchFn, editUrl, token, log);
        return { outcome: decision.action, ...(decision.release ? { versionCode: highestCode(decision.release) } : {}) };
    }
    const { versionCodes, name, releaseNotes } = decision.release;
    const release = { versionCodes, status: 'completed', ...(name ? { name } : {}), ...(releaseNotes ? { releaseNotes } : {}) };
    try {
        await call(fetchFn, `${editUrl}/tracks/${WRITE_TRACK}`, {
            method: 'PUT', headers: { 'content-type': 'application/json' },
            body: JSON.stringify({ track: WRITE_TRACK, releases: [release, ...decision.keep] }),
        }, token);
        await call(fetchFn, `${editUrl}:commit?changesInReviewBehavior=ERROR_IF_IN_REVIEW`, { method: 'POST' }, token);
    } catch (err) {
        if (isEditConflict(err)) {
            log(`${WRITE_TRACK}: edit conflict (another edit committed first)`);
            await dropEdit(fetchFn, editUrl, token, log);
            return { outcome: 'edit-conflict', versionCode: highestCode(decision.release) };
        }
        if (!isInReviewError(err)) throw err;
        log(`${WRITE_TRACK}: commit refused: CHANGES_ALREADY_IN_REVIEW, deleting the edit`);
        await dropEdit(fetchFn, editUrl, token, log);
        return { outcome: 'in-review', versionCode: highestCode(decision.release) };
    }
    return { outcome: 'caught-up', versionCode: highestCode(decision.release) };
}

export function describe(result) {
    const code = result.versionCode ? ` (versionCode ${result.versionCode})` : '';
    return {
        'internal-empty': 'Play internal track has no release; nothing to copy.',
        'no-source': 'Play internal track has no completed release (a draft, in-progress or halted one is never copied); nothing to copy.',
        'edit-conflict': `Closed testing (alpha) is still behind internal testing${code}: another Play edit committed first, twice in a row; it waits for the next daily run.`,
        'up-to-date': 'Closed testing (alpha) is already at or ahead of internal testing.',
        'caught-up': `Closed testing (alpha) now matches internal testing${code}.`,
        'in-review': `Closed testing (alpha) is still behind internal testing${code}: a submission is in review; it waits for the next daily run.`,
        'alpha-staged': `Closed testing (alpha) is behind internal testing${code} and was left alone: it has a staged rollout under way. Finish it in the Play Console.`,
        'alpha-halted': `Closed testing (alpha) is behind internal testing${code} and was left alone: this build is halted there. Resume it in the Play Console or ship a newer build.`,
    }[result.outcome];
}

const FAILED_OUTCOMES = ['in-review', 'edit-conflict']; // behind, and the run must not end green
const WARNED_OUTCOMES = ['alpha-staged', 'alpha-halted']; // behind by the owner's own rollout choice

// Returns true when the run has to end red.
export function report(result, summaryPath = process.env.GITHUB_STEP_SUMMARY) {
    const text = describe(result);
    const failed = FAILED_OUTCOMES.includes(result.outcome);
    const level = failed ? 'error' : WARNED_OUTCOMES.includes(result.outcome) ? 'warning' : null;
    console.log(level ? `::${level} title=Play alpha behind internal::${text}` : `play-alpha-catch-up: ${text}`);
    if (summaryPath) appendFileSync(summaryPath, `${text}\n`);
    return failed;
}

async function main() {
    const [packageName] = process.argv.slice(2);
    if (!packageName) throw new Error('usage: play-alpha-catch-up.mjs <packageName>');
    const token = await getToken(parseAccount(process.env.PLAY_SERVICE_ACCOUNT_JSON));
    const result = await catchUp({ packageName, token, log: (m) => console.log(`play-alpha-catch-up: ${m}`) });
    if (report(result)) process.exitCode = 1;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    main().catch((err) => { console.error(`::error::${err.message}`); process.exit(1); });
}
