// Slice 605: closed testing (Play track `alpha`) always catches up with internal testing.
// Reads the `internal` and `alpha` tracks; when internal's newest versionCode is ahead of alpha's, sets alpha to the same
// release (status `completed`) and commits with ERROR_IF_IN_REVIEW. If Play refuses because changes are in review, the edit is
// deleted and the outcome is `in-review` (the next hourly run retries). Writes only `alpha`; never production or beta.
// Usage: node play-alpha-catch-up.mjs <packageName>. Env: PLAY_SERVICE_ACCOUNT_JSON.
import { appendFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';
import { PlayApiError, call, getToken, isInReviewError } from './play-upload.mjs';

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

// Pure decision: 'internal-empty' | 'no-source' | 'up-to-date' | 'catch-up'. Only a `completed` internal release is a source:
// a draft, inProgress or halted one must never be rolled out to closed testers.
export function decide(internalBody, alphaBody) {
    if (!newestRelease(internalBody)) return { action: 'internal-empty' };
    const internal = newestRelease({ releases: (internalBody.releases ?? []).filter((r) => r.status === 'completed') });
    if (!internal) return { action: 'no-source' };
    if (highestCode(internal) <= highestCode(newestRelease(alphaBody))) return { action: 'up-to-date' };
    return { action: 'catch-up', release: internal };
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

// Returns { outcome: 'internal-empty' | 'no-source' | 'up-to-date' | 'caught-up' | 'in-review' | 'edit-conflict', versionCode? }. Other errors are thrown.
export async function catchUp({ packageName, token, fetchFn = fetch, log = () => {} }) {
    const base = `${API}/${packageName}/edits`;
    const edit = await call(fetchFn, base, { method: 'POST' }, token);
    const editUrl = `${base}/${edit.id}`;
    const internalBody = await readTrack(fetchFn, editUrl, READ_TRACK, token);
    const alphaBody = await readTrack(fetchFn, editUrl, WRITE_TRACK, token);
    const decision = decide(internalBody, alphaBody);
    if (decision.action !== 'catch-up') {
        await dropEdit(fetchFn, editUrl, token, log);
        return { outcome: decision.action };
    }
    const { versionCodes, name, releaseNotes } = decision.release;
    const release = { versionCodes, status: 'completed', ...(name ? { name } : {}), ...(releaseNotes ? { releaseNotes } : {}) };
    try {
        await call(fetchFn, `${editUrl}/tracks/${WRITE_TRACK}`, {
            method: 'PUT', headers: { 'content-type': 'application/json' },
            body: JSON.stringify({ track: WRITE_TRACK, releases: [release] }),
        }, token);
        await call(fetchFn, `${editUrl}:commit?changesInReviewBehavior=ERROR_IF_IN_REVIEW`, { method: 'POST' }, token);
    } catch (err) {
        if (isEditConflict(err)) {
            log(`${WRITE_TRACK}: edit conflict (another edit committed first), the next run retries`);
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
        'edit-conflict': `Another Play edit committed first${code}; the next run retries.`,
        'up-to-date': 'Closed testing (alpha) is already at or ahead of internal testing.',
        'caught-up': `Closed testing (alpha) now matches internal testing${code}.`,
        'in-review': `Closed testing (alpha) is still behind internal testing${code}: a submission is in review; the next run retries.`,
    }[result.outcome];
}

export function report(result, summaryPath = process.env.GITHUB_STEP_SUMMARY) {
    const text = describe(result);
    console.log(result.outcome === 'in-review' ? `::warning title=Play alpha behind internal::${text}` : `play-alpha-catch-up: ${text}`);
    if (summaryPath) appendFileSync(summaryPath, `${text}\n`);
}

async function main() {
    const [packageName] = process.argv.slice(2);
    if (!packageName) throw new Error('usage: play-alpha-catch-up.mjs <packageName>');
    const account = JSON.parse(process.env.PLAY_SERVICE_ACCOUNT_JSON ?? '');
    const token = await getToken(account);
    report(await catchUp({ packageName, token, log: (m) => console.log(`play-alpha-catch-up: ${m}`) }));
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    main().catch((err) => { console.error(`::error::${err.message}`); process.exit(1); });
}
