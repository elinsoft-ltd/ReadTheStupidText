// Slice 478 (tracks: Slice 599): upload an .aab to Google Play's internal testing track WITHOUT ever cancelling a submission in review.
// r0adkll/upload-google-play@v1.1.5 (and v1, the newest) has no `changesInReviewBehavior` input, so its commit
// defaults to CANCEL_IN_REVIEW_AND_SUBMIT. This script commits with ERROR_IF_IN_REVIEW instead; on
// CHANGES_ALREADY_IN_REVIEW it deletes the edit, writes a warning and exits 1 (Slice 780 A1: a refused upload ends red, so
// the release run never looks fine while Play lacks the build; the job is the last of its chain and blocks no other store).
// Dependency-free (fetch + node:crypto). Usage: node play-upload.mjs <packageName> <aab-glob-or-path>
// Env: PLAY_SERVICE_ACCOUNT_JSON (the service account key JSON text).
import { createSign } from 'node:crypto';
import { readFileSync, readdirSync, appendFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { pathToFileURL } from 'node:url';

export const SKIP_NOTICE = 'Play test-track upload skipped: a submission is in review';
export const IN_REVIEW_REASON = 'CHANGES_ALREADY_IN_REVIEW';
const API = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications';
const UPLOAD = 'https://androidpublisher.googleapis.com/upload/androidpublisher/v3/applications';
// A release goes to Play's internal testing track only; never production or any other track. Closed testing gets the newest
// internal build from the daily play-alpha-catch-up run, so Google's review starts at most once a day (owner, 2026-12-26).
export const TEST_TRACK = 'internal';
const SCOPE = 'https://www.googleapis.com/auth/androidpublisher';

export class PlayApiError extends Error {
    constructor(status, body) {
        super(`Play API ${status}: ${typeof body === 'string' ? body : JSON.stringify(body)}`);
        this.status = status;
        this.body = body;
    }
}

// Confirmed against Google's edits.commit reference (context7 /websites/developers_google_android-publisher, 2026-12-05):
// with ERROR_IF_IN_REVIEW and changes in review Play answers HTTP 400, error.status FAILED_PRECONDITION and an
// ErrorInfo detail with reason CHANGES_ALREADY_IN_REVIEW (domain googleapis.com, metadata.method edits.commit).
export function isInReviewError(err) {
    if (!(err instanceof PlayApiError) || err.status !== 400) return false;
    const details = err.body?.error?.details ?? [];
    return details.some((d) => d?.reason === IN_REVIEW_REASON);
}

function b64url(value) {
    return Buffer.from(value).toString('base64url');
}

export function signJwt(account, now = Math.floor(Date.now() / 1000)) {
    const head = b64url(JSON.stringify({ alg: 'RS256', typ: 'JWT' }));
    const claims = b64url(JSON.stringify({
        iss: account.client_email, scope: SCOPE, aud: account.token_uri ?? 'https://oauth2.googleapis.com/token',
        iat: now, exp: now + 3000,
    }));
    const sig = createSign('RSA-SHA256').update(`${head}.${claims}`).sign(account.private_key).toString('base64url');
    return `${head}.${claims}.${sig}`;
}

export async function call(fetchFn, url, init, token) {
    const res = await fetchFn(url, { ...init, headers: { authorization: `Bearer ${token}`, ...(init?.headers ?? {}) } });
    const text = await res.text();
    let body = text;
    try { body = text ? JSON.parse(text) : {}; } catch { /* no-fallback: a non-JSON error body is reported as raw text */ }
    if (!res.ok) throw new PlayApiError(res.status, body);
    return body;
}

export async function getToken(account, fetchFn = fetch) {
    const res = await fetchFn(account.token_uri ?? 'https://oauth2.googleapis.com/token', {
        method: 'POST',
        headers: { 'content-type': 'application/x-www-form-urlencoded' },
        body: new URLSearchParams({ grant_type: 'urn:ietf:params:oauth:grant-type:jwt-bearer', assertion: signJwt(account) }),
    });
    const text = await res.text();
    let body = text;
    try { body = text ? JSON.parse(text) : {}; } catch { /* no-fallback: a non-JSON token error body is reported as raw text */ }
    if (!res.ok) throw new PlayApiError(res.status, body);
    return body.access_token;
}

// One edit, the internal track, one commit.
// Returns { uploaded: true, versionCode } or { uploaded: false, reason: 'in-review' }. Any other error is thrown.
export async function uploadTestTrack({ packageName, aab, token, fetchFn = fetch, log = () => {} }) {
    const base = `${API}/${packageName}/edits`;
    const edit = await call(fetchFn, base, { method: 'POST' }, token);
    const editUrl = `${base}/${edit.id}`;
    const { versionCode } = await call(fetchFn, `${UPLOAD}/${packageName}/edits/${edit.id}/bundles?uploadType=media`,
        { method: 'POST', headers: { 'content-type': 'application/octet-stream' }, body: aab }, token);
    await call(fetchFn, `${editUrl}/tracks/${TEST_TRACK}`, {
        method: 'PUT', headers: { 'content-type': 'application/json' },
        body: JSON.stringify({ track: TEST_TRACK, releases: [{ versionCodes: [String(versionCode)], status: 'completed' }] }),
    }, token);
    try {
        await call(fetchFn, `${editUrl}:commit?changesInReviewBehavior=ERROR_IF_IN_REVIEW`, { method: 'POST' }, token);
    } catch (err) {
        if (!isInReviewError(err)) throw err;
        log(`${TEST_TRACK}: commit refused: CHANGES_ALREADY_IN_REVIEW, deleting the edit`);
        try {
            await call(fetchFn, editUrl, { method: 'DELETE' }, token);
        } catch (delErr) {
            log(`warning: could not delete the edit (it expires by itself): ${delErr.message}`);
        }
        return { uploaded: false, reason: 'in-review' };
    }
    return { uploaded: true, versionCode };
}

export function findAab(spec) {
    if (!spec.includes('*')) return spec;
    const dir = dirname(spec);
    const hit = readdirSync(dir).find((f) => f.endsWith('.aab'));
    if (!hit) throw new Error(`no .aab in ${dir}`);
    return join(dir, hit);
}

// A skipped upload means Play did not get this release: a warning (not a notice) naming the track, plus a summary line.
export function writeSkipWarning(summaryPath = process.env.GITHUB_STEP_SUMMARY) {
    const text = `${SKIP_NOTICE} (not updated: ${TEST_TRACK})`;
    console.log(`::warning title=Play upload::${text}`);
    if (summaryPath) appendFileSync(summaryPath, `${text}\n`);
}

// Slice 780 A1: what the process exit code is for an upload result; a skipped upload is not a success.
export function exitCodeFor(result) {
    return result.uploaded ? 0 : 1;
}

// JSON.parse's own message quotes part of its input, which here is the secret: never pass it on.
export function parseAccount(raw) {
    if (!raw) throw new Error('PLAY_SERVICE_ACCOUNT_JSON is empty');
    try {
        return JSON.parse(raw);
    } catch {
        throw new Error('PLAY_SERVICE_ACCOUNT_JSON is not valid JSON (value not shown)');
    }
}

async function main() {
    const [packageName, spec] = process.argv.slice(2);
    if (!packageName || !spec) throw new Error('usage: play-upload.mjs <packageName> <aab>');
    const token = await getToken(parseAccount(process.env.PLAY_SERVICE_ACCOUNT_JSON));
    const aab = readFileSync(findAab(spec));
    const result = await uploadTestTrack({ packageName, aab, token, log: (m) => console.log(`play-upload: ${m}`) });
    if (result.uploaded) console.log(`play-upload: committed versionCode ${result.versionCode} to ${TEST_TRACK}`);
    else writeSkipWarning();
    process.exitCode = exitCodeFor(result);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    main().catch((err) => { console.error(`::error::${err.message}`); process.exit(1); });
}
