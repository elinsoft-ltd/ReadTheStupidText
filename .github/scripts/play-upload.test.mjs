import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { generateKeyPairSync } from 'node:crypto';
import { mkdtempSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { TEST_TRACK, uploadTestTrack, isInReviewError, PlayApiError, signJwt, getToken, findAab, writeSkipWarning, SKIP_NOTICE, exitCodeFor } from './play-upload.mjs';

// Slice 478: the Play commit never cancels a submission in review. `commit` = the HTTP status the commit answers with.
function fakePlay({ commit = 200, commitBody = {} } = {}) {
    const calls = [];
    const fetchFn = async (url, init) => {
        calls.push({ url, method: init.method });
        let status = 200;
        let body = {};
        if (url.endsWith('/edits') && init.method === 'POST') body = { id: 'e1' };
        else if (url.includes('/bundles')) body = { versionCode: 42 };
        else if (url.includes(':commit')) { status = commit; body = status < 300 ? {} : commitBody; }
        return { ok: status < 300, status, text: async () => JSON.stringify(body) };
    };
    return { calls, fetchFn };
}
const run = (fetchFn, log) => uploadTestTrack({ packageName: 'p', aab: Buffer.from('x'), token: 't', fetchFn, log });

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

test('a release touches only the internal track: one edit, one bundle, one commit with ERROR_IF_IN_REVIEW', async () => {
    const { calls, fetchFn } = fakePlay();
    assert.deepEqual(await run(fetchFn), { uploaded: true, versionCode: 42 });
    assert.equal(TEST_TRACK, 'internal');
    assert.deepEqual(calls.filter((c) => c.url.includes('/tracks/')).map((c) => c.url.split('/tracks/')[1]), ['internal']);
    assert.equal(calls.filter((c) => c.url.includes('/bundles')).length, 1);
    const commits = calls.filter((c) => c.url.includes(':commit'));
    assert.equal(commits.length, 1);
    assert.match(commits[0].url, /changesInReviewBehavior=ERROR_IF_IN_REVIEW$/);
    assert.ok(!calls.some((c) => c.method === 'DELETE'));
    assert.ok(!calls.some((c) => /alpha|production|beta/i.test(c.url)));
});

test('CHANGES_ALREADY_IN_REVIEW deletes the edit and skips without throwing', async () => {
    const { calls, fetchFn } = fakePlay({ commit: 400, commitBody: inReview });
    assert.deepEqual(await run(fetchFn), { uploaded: false, reason: 'in-review' });
    assert.ok(calls.some((c) => c.method === 'DELETE' && c.url.endsWith('/edits/e1')));
});

test('any other commit error is thrown', async () => {
    const { fetchFn } = fakePlay({ commit: 403, commitBody: { error: { code: 403 } } });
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
    assert.deepEqual(result, { uploaded: false, reason: 'in-review' });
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

test('Slice 599: the skip is a ::warning:: naming the internal track, and goes to the step summary', () => {
    const file = join(mkdtempSync(join(tmpdir(), 'play-')), 'summary.md');
    const lines = [];
    const orig = console.log;
    console.log = (m) => lines.push(m);
    try { writeSkipWarning(file); } finally { console.log = orig; }
    assert.deepEqual(lines, ['::warning title=Play upload::Play test-track upload skipped: a submission is in review (not updated: internal)']);
    assert.ok(readFileSync(file, 'utf8').includes(SKIP_NOTICE));
});

test('Slice 780 A1: a skipped (in review) upload ends the step red, a committed one green', () => {
    assert.equal(exitCodeFor({ uploaded: true, versionCode: 7 }), 0);
    assert.equal(exitCodeFor({ uploaded: false, reason: 'in-review' }), 1);
});
