import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { generateKeyPairSync } from 'node:crypto';
import { mkdtempSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { TEST_TRACKS, uploadTestTracks, isInReviewError, PlayApiError, signJwt, getToken, findAab, writeSkipWarning, SKIP_NOTICE, ALPHA_BEHIND_TITLE } from './play-upload.mjs';

// Slice 478: the Play commit never cancels a submission in review. `commits` = the answer to each commit in order
// (internal first, then alpha): a status number, or [status, body].
function fakePlay({ commits = [200, 200], commitBody = {} } = {}) {
    const calls = [];
    let edits = 0;
    let commitNo = 0;
    const fetchFn = async (url, init) => {
        calls.push({ url, method: init.method });
        let status = 200;
        let body = {};
        if (url.endsWith('/edits') && init.method === 'POST') body = { id: `e${++edits}` };
        else if (url.includes('/bundles')) body = { versionCode: 42 };
        else if (url.includes(':commit')) { status = commits[commitNo++] ?? 200; body = status < 300 ? {} : commitBody; }
        return { ok: status < 300, status, text: async () => JSON.stringify(body) };
    };
    return { calls, fetchFn };
}
const run = (fetchFn, log) => uploadTestTracks({ packageName: 'p', aab: Buffer.from('x'), token: 't', fetchFn, log });

// The body Google documents for edits.commit with ERROR_IF_IN_REVIEW (developers.google.com/android-publisher/api-ref/rest/v3/edits/commit).
const inReview = {
    error: {
        code: 400,
        message: 'You already have changes in review. Cancel this review or wait for it to complete before you try again.',
        status: 'FAILED_PRECONDITION',
        details: [{
            '@type': 'type.googleapis.com/google.rpc.ErrorInfo',
            reason: 'CHANGES_ALREADY_IN_REVIEW',
            domain: 'googleapis.com',
            metadata: { editId: '123456790', method: 'edits.commit', service: 'androidpublisher.googleapis.com' },
        }],
    },
};

test('the documented in-review body is recognised only on HTTP 400', () => {
    assert.equal(isInReviewError(new PlayApiError(400, inReview)), true);
    assert.equal(isInReviewError(new PlayApiError(409, inReview)), false);
});

test('Slice 599 review #2: alpha failing after internal committed logs the committed track and versionCode, then rethrows', async () => {
    const { fetchFn } = fakePlay({ commits: [200, 500] });
    const logs = [];
    await assert.rejects(run(fetchFn, (m) => logs.push(m)), PlayApiError);
    assert.ok(logs.some((m) => /alpha failed after internal committed versionCode 42/.test(m)), logs.join('|'));
});

test('commit always asks for ERROR_IF_IN_REVIEW', async () => {
    const { calls, fetchFn } = fakePlay();
    const result = await run(fetchFn);
    assert.deepEqual(result, { versionCode: 42, committed: ['internal', 'alpha'], skipped: [] });
    const commits = calls.filter((c) => c.url.includes(':commit'));
    assert.equal(commits.length, 2);
    for (const commit of commits) assert.match(commit.url, /changesInReviewBehavior=ERROR_IF_IN_REVIEW$/);
    assert.ok(!calls.some((c) => c.method === 'DELETE'));
});

test('Slice 599: internal then alpha, each its own edit and commit, one bundle upload, no call names production or another track', async () => {
    const { calls, fetchFn } = fakePlay();
    await run(fetchFn);
    const trackCalls = calls.filter((c) => c.url.includes('/tracks/'));
    assert.deepEqual(trackCalls.map((c) => c.url.split('/tracks/')[1]), ['internal', 'alpha']);
    assert.deepEqual(trackCalls.map((c) => c.url.match(/edits\/(e\d)/)[1]), ['e1', 'e2']);
    assert.deepEqual(TEST_TRACKS, ['internal', 'alpha']);
    assert.equal(calls.filter((c) => c.url.includes(':commit')).length, 2);
    assert.equal(calls.filter((c) => c.url.includes('/bundles')).length, 1);
    assert.ok(!calls.some((c) => /production|beta/i.test(c.url)));
});

test('Slice 599: an alpha review does not block internal', async () => {
    const { calls, fetchFn } = fakePlay({ commits: [200, 400], commitBody: inReview });
    const result = await run(fetchFn);
    assert.deepEqual(result, { versionCode: 42, committed: ['internal'], skipped: ['alpha'] });
    assert.ok(calls.some((c) => c.method === 'DELETE' && c.url.endsWith('/edits/e2')));
});

test('Slice 599: an internal review still updates alpha, re-uploading the bundle in its own edit', async () => {
    const { calls, fetchFn } = fakePlay({ commits: [400, 200], commitBody: inReview });
    const result = await run(fetchFn);
    assert.deepEqual(result, { versionCode: 42, committed: ['alpha'], skipped: ['internal'] });
    assert.equal(calls.filter((c) => c.url.includes('/bundles')).length, 2);
    assert.ok(calls.some((c) => c.method === 'DELETE' && c.url.endsWith('/edits/e1')));
});

test('CHANGES_ALREADY_IN_REVIEW on both tracks deletes both edits and skips without throwing', async () => {
    const { calls, fetchFn } = fakePlay({ commits: [400, 400], commitBody: inReview });
    const result = await run(fetchFn);
    assert.deepEqual(result, { versionCode: undefined, committed: [], skipped: ['internal', 'alpha'] });
    assert.equal(calls.filter((c) => c.method === 'DELETE').length, 2);
});

test('any other commit error is thrown', async () => {
    const { fetchFn } = fakePlay({ commits: [403], commitBody: { error: { code: 403 } } });
    await assert.rejects(run(fetchFn), PlayApiError);
});

test('a 400 without the in-review reason is not an in-review error', () => {
    assert.equal(isInReviewError(new PlayApiError(400, { error: { details: [{ reason: 'OTHER' }] } })), false);
    assert.equal(isInReviewError(new PlayApiError(400, 'raw text')), false);
    assert.equal(isInReviewError(new Error('x')), false);
});

test('signJwt makes a three-part RS256 token', () => {
    const { privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
    const pem = privateKey.export({ type: 'pkcs8', format: 'pem' });
    const jwt = signJwt({ client_email: 'a@b', private_key: pem }, 1000);
    assert.equal(jwt.split('.').length, 3);
});

test('a failing edit DELETE after an in-review refusal still skips', async () => {
    const calls = [];
    const logs = [];
    const fetchFn = async (url, init) => {
        calls.push(init.method);
        if (init.method === 'DELETE') return { ok: false, status: 503, text: async () => 'unavailable' };
        if (url.includes(':commit')) return { ok: false, status: 400, text: async () => JSON.stringify(inReview) };
        const body = url.includes('/bundles') ? { versionCode: 42 } : { id: 'e1' };
        return { ok: true, status: 200, text: async () => JSON.stringify(body) };
    };
    const result = await run(fetchFn, (m) => logs.push(m));
    assert.deepEqual(result.skipped, ['internal', 'alpha']);
    assert.ok(calls.includes('DELETE'));
    assert.ok(logs.some((m) => m.includes('warning')));
});

test('getToken returns the access token', async () => {
    const { privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
    const account = { client_email: 'a@b', private_key: privateKey.export({ type: 'pkcs8', format: 'pem' }) };
    const fetchFn = async () => ({ ok: true, status: 200, text: async () => JSON.stringify({ access_token: 'tok' }) });
    assert.equal(await getToken(account, fetchFn), 'tok');
});

test('getToken reports the HTTP status for a non-JSON error body', async () => {
    const { privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
    const account = { client_email: 'a@b', private_key: privateKey.export({ type: 'pkcs8', format: 'pem' }) };
    const fetchFn = async () => ({ ok: false, status: 502, text: async () => '<html>Bad Gateway</html>' });
    await assert.rejects(getToken(account, fetchFn), (err) => err instanceof PlayApiError && err.status === 502);
});

test('findAab returns a plain path and resolves a glob to the .aab', () => {
    const dir = mkdtempSync(join(tmpdir(), 'aab-'));
    writeFileSync(join(dir, 'notes.txt'), 'x');
    writeFileSync(join(dir, 'app.aab'), 'x');
    assert.equal(findAab('some/file.aab'), 'some/file.aab');
    assert.equal(findAab(join(dir, '*.aab')), join(dir, 'app.aab'));
    const empty = mkdtempSync(join(tmpdir(), 'aab-'));
    assert.throws(() => findAab(join(empty, '*.aab')), /no \.aab/);
});

const RUNS_PLAY_UPLOAD = /^\s*(- )?(run: )?node \.github\/scripts\/play-upload\.mjs /m;

test('the search for workflows that run play-upload.mjs sees every way a step can be written (Slice 719)', () => {
    const command = 'node .github/scripts/play-upload.mjs x';
    for (const step of [`      - run: ${command}`, `        run: ${command}`, `        run: |\n          ${command}`]) assert.match(step, RUNS_PLAY_UPLOAD);
    assert.doesNotMatch(`      # ${command}`, RUNS_PLAY_UPLOAD);
});

test('Slice 521: play-submit.yml (both packages) and release-dino.yml are the workflows that run play-upload.mjs, and none uses the r0adkll action', () => {
    const here = dirname(fileURLToPath(import.meta.url));
    const workflows = join(here, '..', 'workflows');
    const callers = readdirSync(workflows).filter((file) => RUNS_PLAY_UPLOAD.test(readFileSync(join(workflows, file), 'utf8')));
    assert.deepEqual(callers.sort(), ['play-submit.yml', 'release-dino.yml']);
    const yml = readFileSync(join(workflows, 'play-submit.yml'), 'utf8');
    for (const pkg of ['uk.sirous.readthestupidtext', 'uk.sirous.dinoreader']) assert.ok(yml.includes(pkg), `play-submit.yml must name ${pkg}`);
    assert.ok(yml.includes('node .github/scripts/play-upload.mjs "$PACKAGE" '), 'play-submit.yml must call play-upload.mjs');
    for (const file of ['release-rtst.yml', 'release-dino.yml', 'play-submit.yml']) {
        const text = readFileSync(join(here, '..', 'workflows', file), 'utf8');
        assert.ok(!/uses:\s*r0adkll\/upload-google-play/.test(text), `${file} must not use r0adkll/upload-google-play`);
    }
});

test('Slice 621: a broken secret ends the upload without quoting any of it', () => {
    const script = join(dirname(fileURLToPath(import.meta.url)), 'play-upload.mjs');
    const env = { ...process.env, PLAY_SERVICE_ACCOUNT_JSON: '{"private_key": SECRETVALUE' };
    const result = spawnSync(process.execPath, [script, 'p', 'x.aab'], { env, encoding: 'utf8' });
    assert.equal(result.status, 1);
    assert.match(result.stderr, /PLAY_SERVICE_ACCOUNT_JSON is not valid JSON \(value not shown\)/);
    assert.doesNotMatch(result.stdout + result.stderr, /SECRET|private_key/);
});

test('Slice 599: the skip is a ::warning:: naming the skipped tracks, and goes to the step summary', () => {
    const file = join(mkdtempSync(join(tmpdir(), 'play-')), 'summary.md');
    const lines = [];
    const orig = console.log;
    console.log = (m) => lines.push(m);
    try { writeSkipWarning(['internal', 'alpha'], file); } finally { console.log = orig; }
    assert.match(lines[0], /^::warning title=Play upload::Play test-track upload skipped: a submission is in review \(not updated: internal, alpha\)$/);
    assert.ok(readFileSync(file, 'utf8').includes(SKIP_NOTICE));
    assert.match(readFileSync(file, 'utf8'), /internal, alpha/);
});

test('Slice 605: a skipped alpha gets a named "behind internal" annotation and a summary heading; an internal-only skip does not', () => {
    const dir = mkdtempSync(join(tmpdir(), 'play-'));
    const lines = [];
    const orig = console.log;
    console.log = (m) => lines.push(m);
    const alphaFile = join(dir, 'a.md');
    const internalFile = join(dir, 'i.md');
    try { writeSkipWarning(['alpha'], alphaFile); writeSkipWarning(['internal'], internalFile); } finally { console.log = orig; }
    assert.ok(lines.some((l) => l.startsWith(`::warning title=${ALPHA_BEHIND_TITLE}::`)), lines.join('|'));
    assert.equal(lines.filter((l) => l.includes(ALPHA_BEHIND_TITLE)).length, 1);
    assert.match(readFileSync(alphaFile, 'utf8'), new RegExp(`^## ${ALPHA_BEHIND_TITLE}`));
    assert.doesNotMatch(readFileSync(internalFile, 'utf8'), /behind internal/);
});
