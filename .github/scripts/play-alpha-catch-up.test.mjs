import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { catchUp, decide, newestRelease, describe, report } from './play-alpha-catch-up.mjs';
import { parseAccount } from './play-upload.mjs';

const rel = (...codes) => ({ track: 't', releases: [{ versionCodes: codes.map(String), status: 'completed', name: `v${codes[0]}` }] });
const inReview = { error: { code: 400, status: 'FAILED_PRECONDITION', details: [{ reason: 'CHANGES_ALREADY_IN_REVIEW' }] } };

function fakePlay({ internal, alpha, commit = 200 }) {
    const calls = [];
    const fetchFn = async (url, init = {}) => {
        const method = init.method ?? 'GET';
        calls.push({ url, method, body: init.body });
        let status = 200;
        let body = {};
        if (url.endsWith('/edits') && method === 'POST') body = { id: 'e1' };
        else if (url.endsWith('/tracks/internal')) body = internal;
        else if (url.endsWith('/tracks/alpha') && method === 'GET') { if (alpha === undefined) status = 404; else body = alpha; }
        else if (url.includes(':commit')) { status = commit; body = status < 300 ? {} : inReview; }
        return { ok: status < 300, status, text: async () => JSON.stringify(body) };
    };
    return { calls, fetchFn };
}
const run = (fake) => catchUp({ packageName: 'p', token: 't', fetchFn: fake.fetchFn });

test('internal ahead: alpha is set to the same release, completed, and committed with ERROR_IF_IN_REVIEW', async () => {
    const fake = fakePlay({ internal: rel(1138003), alpha: rel(1137008) });
    assert.deepEqual(await run(fake), { outcome: 'caught-up', versionCode: 1138003 });
    const put = fake.calls.find((c) => c.method === 'PUT');
    assert.ok(put.url.endsWith('/tracks/alpha'));
    assert.deepEqual(JSON.parse(put.body), { track: 'alpha', releases: [{ versionCodes: ['1138003'], status: 'completed', name: 'v1138003' }] });
    assert.match(fake.calls.find((c) => c.url.includes(':commit')).url, /changesInReviewBehavior=ERROR_IF_IN_REVIEW$/);
});

test('alpha missing (404) counts as behind', async () => {
    assert.equal((await run(fakePlay({ internal: rel(5) }))).outcome, 'caught-up');
});

test('equal: nothing is written, the edit is deleted', async () => {
    const fake = fakePlay({ internal: rel(7), alpha: rel(7) });
    assert.deepEqual(await run(fake), { outcome: 'up-to-date' });
    assert.ok(!fake.calls.some((c) => c.method === 'PUT' || c.url.includes(':commit')));
    assert.ok(fake.calls.some((c) => c.method === 'DELETE'));
});

test('alpha ahead of internal: left alone', async () => {
    const fake = fakePlay({ internal: rel(7), alpha: rel(9) });
    assert.equal((await run(fake)).outcome, 'up-to-date');
    assert.ok(!fake.calls.some((c) => c.method === 'PUT'));
});

test('internal empty: nothing to copy', async () => {
    const fake = fakePlay({ internal: { track: 'internal' }, alpha: rel(3) });
    assert.deepEqual(await run(fake), { outcome: 'internal-empty' });
    assert.ok(!fake.calls.some((c) => c.method === 'PUT'));
});

test('alpha refused as in review: edit deleted, in-review outcome, no throw', async () => {
    const fake = fakePlay({ internal: rel(8), alpha: rel(3), commit: 400 });
    assert.deepEqual(await run(fake), { outcome: 'in-review', versionCode: 8 });
    assert.ok(fake.calls.some((c) => c.method === 'DELETE'));
});

test('any other commit error is thrown', async () => {
    await assert.rejects(run(fakePlay({ internal: rel(8), alpha: rel(3), commit: 500 })), /Play API 500/);
});

test('no call names a track other than internal (read) and alpha; internal is never written', async () => {
    const fake = fakePlay({ internal: rel(8), alpha: rel(3) });
    await run(fake);
    const tracks = fake.calls.filter((c) => c.url.includes('/tracks/'));
    for (const c of tracks) assert.match(c.url, /\/tracks\/(internal|alpha)$/);
    assert.ok(tracks.filter((c) => c.method !== 'GET').every((c) => c.url.endsWith('/tracks/alpha')));
    assert.ok(!fake.calls.some((c) => /production|beta/i.test(c.url)));
});

test('newest release wins by highest versionCode; decide handles empty bodies', () => {
    const body = { releases: [{ versionCodes: ['2'] }, { versionCodes: ['9', '4'] }, { versionCodes: [] }] };
    assert.deepEqual(newestRelease(body).versionCodes, ['9', '4']);
    assert.equal(newestRelease({}), undefined);
    assert.equal(decide({}, {}).action, 'internal-empty');
});

test('report: in-review is a named error, written to the summary', () => {
    const file = join(mkdtempSync(join(tmpdir(), 'cu-')), 's.md');
    const lines = [];
    const orig = console.log;
    console.log = (m) => lines.push(m);
    try { report({ outcome: 'in-review', versionCode: 8 }, file); } finally { console.log = orig; }
    assert.match(lines[0], /^::error title=Play alpha behind internal::/);
    assert.equal(readFileSync(file, 'utf8').trim(), describe({ outcome: 'in-review', versionCode: 8 }));
});

test('only a completed internal release is a source: draft, inProgress and halted give no-source and write nothing', async () => {
    for (const status of ['draft', 'inProgress', 'halted']) {
        const internal = { releases: [{ versionCodes: ['1139000'], status }] };
        assert.deepEqual(decide(internal, rel(1138003)), { action: 'no-source' }, status);
        const fake = fakePlay({ internal, alpha: rel(1138003) });
        assert.deepEqual(await run(fake), { outcome: 'no-source' }, status);
        assert.ok(!fake.calls.some((c) => c.method === 'PUT' || c.url.includes(':commit')), status);
        assert.ok(fake.calls.some((c) => c.method === 'DELETE'), status);
    }
});

test('a completed release is copied even when a newer draft sits above it', () => {
    const internal = { releases: [{ versionCodes: ['9'], status: 'draft' }, { versionCodes: ['8'], status: 'completed' }] };
    const decision = decide(internal, rel(3));
    assert.equal(decision.action, 'catch-up');
    assert.deepEqual(decision.release.versionCodes, ['8']);
});

test('an edit conflict (409, or 400 obsolete) is a soft retry-next-run outcome, not a throw', async () => {
    for (const [status, body] of [[409, { error: { code: 409, message: 'conflict' } }], [400, { error: { code: 400, message: 'Edit obsolete' } }]]) {
        const calls = [];
        const fetchFn = async (url, init = {}) => {
            const method = init.method ?? 'GET';
            calls.push({ url, method });
            let st = 200;
            let b = {};
            if (url.endsWith('/edits') && method === 'POST') b = { id: 'e1' };
            else if (url.endsWith('/tracks/internal')) b = rel(8);
            else if (url.endsWith('/tracks/alpha') && method === 'GET') b = rel(3);
            else if (url.includes(':commit')) { st = status; b = body; }
            return { ok: st < 300, status: st, text: async () => JSON.stringify(b) };
        };
        assert.deepEqual(await catchUp({ packageName: 'p', token: 't', fetchFn }), { outcome: 'edit-conflict', versionCode: 8 }, String(status));
        assert.ok(calls.some((c) => c.method === 'DELETE'));
        assert.equal(calls.filter((c) => c.url.includes(':commit')).length, 2, 'tried once more on a new edit');
    }
});

const release = (code, status, extra = {}) => ({ versionCodes: [String(code)], status, ...extra });
const track = (...releases) => ({ releases });

test('the PUT keeps alpha draft and halted releases as read, and replaces only the completed one', async () => {
    const draft = release(12, 'draft', { name: 'next' });
    const halted = release(10, 'halted', { userFraction: 0.2 });
    const fake = fakePlay({ internal: rel(8), alpha: track(release(3, 'completed'), draft, halted) });
    assert.equal((await run(fake)).outcome, 'caught-up');
    const sent = JSON.parse(fake.calls.find((c) => c.method === 'PUT').body).releases;
    assert.deepEqual(sent.slice(1), [draft, halted]);
    assert.deepEqual(sent[0].versionCodes, ['8']);
});

test('draft and halted releases older than the build being copied are not sent back', () => {
    const newer = release(12, 'draft');
    const decision = decide(rel(8), track(release(3, 'completed'), release(5, 'halted'), release(6, 'draft'), newer));
    assert.deepEqual(decision.keep, [newer]);
});

test('a draft or halted alpha release with no versionCodes goes back as read', async () => {
    const draft = { status: 'draft', name: 'next' };
    const halted = { status: 'halted', versionCodes: [] };
    const fake = fakePlay({ internal: rel(8), alpha: track(release(3, 'completed'), draft, halted) });
    assert.equal((await run(fake)).outcome, 'caught-up');
    const sent = JSON.parse(fake.calls.find((c) => c.method === 'PUT').body).releases;
    assert.deepEqual(sent.slice(1), [draft, halted]);
});

test('a draft of the very build being copied is replaced by it, not sent twice', () => {
    assert.deepEqual(decide(rel(8), track(release(3, 'completed'), release(8, 'draft'))).keep, []);
});

test('a staged alpha rollout behind internal is never written over', async () => {
    const fake = fakePlay({ internal: rel(8), alpha: track(release(5, 'inProgress', { userFraction: 0.5 }), release(3, 'completed')) });
    assert.deepEqual(await run(fake), { outcome: 'alpha-staged', versionCode: 8 });
    assert.ok(!fake.calls.some((c) => c.method === 'PUT' || c.url.includes(':commit')));
    assert.ok(fake.calls.some((c) => c.method === 'DELETE'));
});

test('a staged alpha rollout of the internal build is up to date', () => {
    assert.equal(decide(rel(8), track(release(8, 'inProgress', { userFraction: 0.5 }))).action, 'up-to-date');
});

test('a halted or draft alpha with a higher code does not count as up to date', () => {
    for (const status of ['halted', 'draft']) {
        const decision = decide(rel(8), track(release(9, status), release(3, 'completed')));
        assert.equal(decision.action, 'catch-up', status);
        assert.deepEqual(decision.keep, [release(9, status)], status);
    }
});

test('a build halted on alpha is not resumed, and is not called up to date', async () => {
    const fake = fakePlay({ internal: rel(8), alpha: track(release(8, 'halted'), release(3, 'completed')) });
    assert.deepEqual(await run(fake), { outcome: 'alpha-halted', versionCode: 8 });
    assert.ok(!fake.calls.some((c) => c.method === 'PUT'));
});

test('an edit conflict that clears on the second try ends caught-up', async () => {
    const fake = fakePlay({ internal: rel(8), alpha: rel(3) });
    let commits = 0;
    const fetchFn = async (url, init) => {
        if (url.includes(':commit') && commits++ === 0) return { ok: false, status: 409, text: async () => '{}' };
        return fake.fetchFn(url, init);
    };
    assert.equal((await catchUp({ packageName: 'p', token: 't', fetchFn })).outcome, 'caught-up');
});

test('in-review and a repeated edit conflict end the run red; a staged or halted alpha warns; the rest pass', () => {
    const file = join(mkdtempSync(join(tmpdir(), 'cu-')), 's.md');
    const orig = console.log;
    const lines = [];
    console.log = (m) => lines.push(m);
    try {
        for (const outcome of ['in-review', 'edit-conflict']) assert.equal(report({ outcome, versionCode: 8 }, file), true, outcome);
        for (const outcome of ['alpha-staged', 'alpha-halted']) assert.equal(report({ outcome, versionCode: 8 }, file), false, outcome);
        for (const outcome of ['caught-up', 'up-to-date', 'internal-empty', 'no-source']) assert.equal(report({ outcome }, file), false, outcome);
    } finally { console.log = orig; }
    assert.deepEqual(lines.slice(0, 4).map((l) => l.split(' ')[0]), ['::error', '::error', '::warning', '::warning']);
    assert.ok(lines.slice(4).every((l) => l.startsWith('play-alpha-catch-up: ')));
});

test('a broken secret is reported without quoting any of it', () => {
    const raw = '{"private_key": SECRETVALUE';
    assert.throws(() => parseAccount(raw), (err) => err.message === 'PLAY_SERVICE_ACCOUNT_JSON is not valid JSON (value not shown)');
    assert.throws(() => parseAccount(''), /is empty/);
    assert.throws(() => parseAccount(undefined), /is empty/);
    assert.deepEqual(parseAccount('{"a":1}'), { a: 1 });
});
