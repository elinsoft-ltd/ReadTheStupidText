import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { catchUp, decide, newestRelease, describe, report } from './play-alpha-catch-up.mjs';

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

test('report: in-review is a named warning, written to the summary', () => {
    const file = join(mkdtempSync(join(tmpdir(), 'cu-')), 's.md');
    const lines = [];
    const orig = console.log;
    console.log = (m) => lines.push(m);
    try { report({ outcome: 'in-review', versionCode: 8 }, file); } finally { console.log = orig; }
    assert.match(lines[0], /^::warning title=Play alpha behind internal::/);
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
    }
});
