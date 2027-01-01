import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { OUTSIDE_CAUSE_LINE } from './retry.mjs';
import { SERVICES, TRIES, downServices, preflight, probeStatus, serviceIsUp, urlIsUp } from './mac-preflight.mjs';

const noSleep = async () => {};
const answering = (status) => async () => ({ status });
const refusing = async () => { throw new Error('ECONNREFUSED'); };

test('2xx and 3xx-followed answers are up', async () => {
    assert.equal(await urlIsUp('u', { fetch: answering(200), sleep: noSleep }), true);
});

test('404 counts as up', async () => {
    assert.equal(await urlIsUp('u', { fetch: answering(404), sleep: noSleep }), true);
});

test('5xx is down after 3 tries', async () => {
    let asked = 0;
    const fetch = async () => { asked++; return { status: 503 }; };
    assert.equal(await urlIsUp('u', { fetch, sleep: noSleep }), false);
    assert.equal(asked, TRIES);
});

test('403 is down', async () => {
    assert.equal(await urlIsUp('u', { fetch: answering(403), sleep: noSleep }), false);
});

test('no answer is down and probeStatus gives null', async () => {
    assert.equal(await probeStatus('u', refusing), null);
    assert.equal(await urlIsUp('u', { fetch: refusing, sleep: noSleep }), false);
});

test('a later try that answers makes it up (3 tries)', async () => {
    let asked = 0;
    const fetch = async () => ({ status: ++asked < 3 ? 502 : 200 });
    assert.equal(await urlIsUp('u', { fetch, sleep: noSleep }), true);
    assert.equal(asked, 3);
});

test('one of two sources answering is enough', async () => {
    const fetch = async (url) => ({ status: url === 'a' ? 500 : 200 });
    assert.equal(await serviceIsUp({ name: 's', urls: ['a', 'b'] }, { fetch, sleep: noSleep }), true);
    assert.equal(await serviceIsUp({ name: 's', urls: ['a', 'a'] }, { fetch, sleep: noSleep }), false);
});

test('ios asks only .NET and NuGet; shots also asks Homebrew; sim does not', () => {
    const names = (job) => SERVICES[job].map((s) => s.name);
    assert.deepEqual(names('ios'), ['.NET download', 'NuGet']);
    assert.ok(names('shots').includes('Homebrew'));
    assert.ok(!names('sim').includes('Homebrew'));
});

test('downServices names the down ones; unknown job throws', async () => {
    const fetch = async (url) => ({ status: url.includes('nuget') ? 500 : 200 });
    assert.deepEqual(await downServices('ios', { fetch, sleep: noSleep }), ['NuGet']);
    await assert.rejects(downServices('nope'));
});

test('marker written only on failure', async () => {
    let marks = 0;
    const lines = [];
    const deps = (fetch) => ({ fetch, sleep: noSleep, mark: () => marks++, log: (l) => lines.push(l) });
    assert.equal(await preflight('ios', deps(answering(200))), 0);
    assert.equal(marks, 0);
    assert.equal(await preflight('ios', deps(answering(503))), 1);
    assert.equal(marks, 1);
    assert.match(lines.join('\n'), /NuGet/);
});

test('the real marker line goes to GITHUB_ENV when a service is down, and nothing is written when all are up', async () => {
    const dir = mkdtempSync(join(tmpdir(), 'preflight-'));
    const env = join(dir, 'env');
    const before = process.env.GITHUB_ENV;
    process.env.GITHUB_ENV = env;
    try {
        assert.equal(await preflight('ios', { fetch: answering(200), sleep: noSleep, log: () => {} }), 0);
        assert.equal(existsSync(env), false);
        assert.equal(await preflight('ios', { fetch: answering(503), sleep: noSleep, log: () => {} }), 1);
        assert.equal(readFileSync(env, 'utf8'), `${OUTSIDE_CAUSE_LINE}\n`);
    } finally {
        if (before === undefined) delete process.env.GITHUB_ENV; else process.env.GITHUB_ENV = before;
    }
});

test('an unknown job exits 2 and writes no marker', () => {
    const dir = mkdtempSync(join(tmpdir(), 'preflight-'));
    const env = join(dir, 'env');
    const script = fileURLToPath(new URL('./mac-preflight.mjs', import.meta.url));
    const r = spawnSync('node', [script, 'bogus'], { env: { ...process.env, GITHUB_ENV: env }, encoding: 'utf8' });
    assert.equal(r.status, 2);
    assert.equal(existsSync(env), false);
});

test('the book fetch outage is asked: the Cloudflare API behind `wrangler r2 object get --remote`, not only the Worker', async () => {
    for (const job of ['sim', 'shots']) assert.ok(SERVICES[job].some((s) => s.urls.some((u) => u.startsWith('https://api.cloudflare.com/'))), job);
    const fetch = async (url) => ({ status: url.startsWith('https://api.cloudflare.com/') ? 503 : 200 });
    assert.deepEqual(await downServices('sim', { fetch, sleep: noSleep }), ['Cloudflare API (book fetch)']);
});

test('the Java probe asks the manifest setup-java reads, and the archive as the other source', async () => {
    const java = SERVICES.sim.find((s) => s.name === 'Java download');
    assert.ok(java.urls.includes('https://aka.ms/download-jdk/microsoft-openjdk-versions.json'));
    const manifestOnly = async (url) => ({ status: url.endsWith('versions.json') ? 200 : 503 });
    assert.equal(await serviceIsUp(java, { fetch: manifestOnly, sleep: noSleep }), true);
});

test('the Cloudflare API answering 403 or nothing is a warning and does not fail the preflight; a 5xx still does (Slice 794)', async () => {
    for (const apiAnswer of [async () => ({ status: 403 }), refusing]) {
        const lines = [];
        let marks = 0;
        const fetch = async (url, init) => (url.startsWith('https://api.cloudflare.com/') ? apiAnswer(url, init) : { status: 200 });
        const deps = { fetch, sleep: noSleep, mark: () => marks++, log: (l) => lines.push(l) };
        assert.deepEqual(await downServices('sim', deps), []);
        assert.equal(await preflight('sim', deps), 0);
        assert.equal(marks, 0);
        assert.match(lines.join('\n'), /::warning::.*Cloudflare API \(book fetch\)/);
    }
    const down = async (url) => ({ status: url.startsWith('https://api.cloudflare.com/') ? 502 : 200 });
    assert.equal(await preflight('sim', { fetch: down, sleep: noSleep, mark: () => {}, log: () => {} }), 1);
});

test('a 403 from a service not marked unclearIsWarning is still down', async () => {
    const fetch = async (url) => ({ status: url.includes('nuget') ? 403 : 200 });
    assert.deepEqual(await downServices('ios', { fetch, sleep: noSleep }), ['NuGet']);
});
