// Run: node --test .github/scripts/check-no-store-deletes.test.mjs (Slice 806 B4)
import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { findStoreDeletes, isJudged } from './check-no-store-deletes.mjs';

const found = (path, text) => findStoreDeletes([{ path, text }]).map((item) => item.rule);

test('each way the repo has deleted from a store bucket is found', () => {
    assert.deepEqual(found('a.mjs', "const B = 'readthestupidtext-downloads';\nrun(['r2', 'object', 'delete', B])"), ['wrangler r2 object delete']);
    assert.deepEqual(found('a.mjs', "import { BUCKET_NAME, wranglerDeleteArgs } from './r2-wrangler.mjs';"), ['wranglerDeleteArgs']);
    assert.deepEqual(found('a.mjs', "const FREE_BUCKET_NAME = 'dino-free-files';\nawait fetch(url, { method: 'DELETE' });"), ['REST DELETE (fetch)']);
    assert.deepEqual(found('a.ps1', "$FreeBucket = 'dino-free-files'\nInvoke-RestMethod -Uri $u -Headers $h -Method Delete"), ['REST DELETE (PowerShell)']);
    assert.deepEqual(found('a.sh', 'B=readthestupidtext-downloads\ncurl -X DELETE "$URL"'), ['REST DELETE (curl)']);
    assert.deepEqual(found('a.yml', 'run: npx wrangler r2 object delete readthestupidtext-downloads/x --remote'), ['wrangler r2 object delete']);
    assert.deepEqual(found('w.ts', 'await env.DOWNLOADS.delete(key);'), ['R2 binding delete']);
    assert.deepEqual(found('w.ts', 'const bucket = env.DOWNLOADS;\nawait bucket.delete(key);'), ['R2 binding delete']);
    assert.deepEqual(found('a.sh', 'aws s3 rm s3://x --recursive # dino-free-files'), ['S3 delete']);
    assert.deepEqual(found('a.sh', 'rclone purge r2:dino-free-files'), ['rclone delete']);
    assert.deepEqual(found('a.sh', 'npx wrangler r2 bucket delete dino-free-files'), ['wrangler r2 bucket delete']);
});

test('a delete through a helper that takes the method as an argument, in any script language, is found', () => {
    assert.deepEqual(found('a.mjs', "const FREE_BUCKET = 'dino-free-files';\nawait call('DELETE', path);"), ['REST DELETE (fetch)']);
    assert.deepEqual(found('a.cjs', "const FREE_BUCKET = 'dino-free-files';\ninit.method = 'DELETE';"), ['REST DELETE (fetch)']);
    assert.deepEqual(found('tools/a.py', 'BUCKET = "readthestupidtext-downloads"\nrun(["r2", "object", "delete", key])'), ['wrangler r2 object delete']);
    assert.deepEqual(found('tools/a.psm1', "$FreeBucket = 'dino-free-files'\nInvoke-RestMethod -Uri $u -Method Delete"), ['REST DELETE (PowerShell)']);
});

test('a binding delete in any spelling of the Worker\'s code is found', () => {
    const spellings = [
        'await env.DOWNLOADS?.delete(key);',
        'await env.DOWNLOADS!.delete(key);',
        'await env["DOWNLOADS"].delete(key);',
        "await env['DOWNLOADS']?.delete(key);",
        'await env.FREE_BUCKET.delete(key);',
        'await env.FREE_BUCKET?.delete(key);',
        'await env["FREE_BUCKET"]!.delete(key);',
        'const bucket = env.DOWNLOADS;\nawait bucket?.delete(key);',
    ];
    for (const text of spellings) assert.deepEqual(found('w.ts', text), ['R2 binding delete'], text);
});

test('the line number is reported', () => {
    const [item] = findStoreDeletes([{ path: 'a.mjs', text: "// dino-free-files\n\nawait api({ method: 'DELETE' });" }]);
    assert.deepEqual(item, { path: 'a.mjs', line: 3, rule: 'REST DELETE (fetch)' });
});

test('a clean repo: puts, gets, lists and purges of other things are not deletes', () => {
    assert.deepEqual(found('a.mjs', "const BUCKET_NAME = 'readthestupidtext-downloads';\nrun(['r2', 'object', 'put', BUCKET_NAME]);\nrun(['r2', 'object', 'get', BUCKET_NAME]);\ncache.delete(url); map.delete(key);"), []);
    assert.deepEqual(found('w.ts', 'await env.DOWNLOADS.put(key, body); await env.DOWNLOADS.get(key); await env.DOWNLOADS.list({ prefix });'), []);
    assert.deepEqual(found('a.ps1', "$FreeBucket = 'dino-free-files'\nInvoke-RestMethod -Uri $u -Method Get\nRemove-Item $tempFile"), []);
});

test('a delete on something that is not a store bucket is not judged (the content store, the stores\' own APIs)', () => {
    assert.deepEqual(found('tools/dino/content/x.mjs', "const b = 'dino-content-source'; run(['r2', 'object', 'delete', b]);"), []);
    assert.deepEqual(found('.github/scripts/play-upload.mjs', "await fetch(url, { method: 'DELETE' });"), []);
});

test('this tree has no delete left, and every script that names a store bucket is judged, the free-cdn and content tools too', () => {
    const root = fileURLToPath(new URL('../../', import.meta.url));
    const run = spawnSync(process.execPath, [join(root, '.github/scripts/check-no-store-deletes.mjs')], { cwd: root, encoding: 'utf8' });
    assert.equal(run.status, 0, run.stdout);
    assert.match(run.stdout, /no script, tool, workflow or Worker file deletes/, 'the check really ran');
    for (const path of ['.github/scripts/publish-store-books.mjs', '.github/scripts/r2-wrangler.mjs', 'tools/dino/upload-store-story.ps1', 'tools/dino/free-cdn/setup.mjs', 'tools/dino/free-cdn/backfill.mjs', 'tools/dino/content/store.mjs', 'tools/dino/content/backup.mjs', 'tools/dino/sonos-subscribe/subscribe_clips.py', 'worker/stories.ts']) {
        assert.equal(isJudged(path), true, path);
        assert.ok(existsSync(join(root, path)), `${path} is gone: name its successor here`);
    }
});

test('the pull request gate runs the check on every pull request', () => {
    const gate = readFileSync(new URL('../workflows/pr-gate.yml', import.meta.url), 'utf8').replaceAll('\r\n', '\n');
    const job = gate.split(/\n(?= {2}[\w-]+:\n)/).find((part) => part.startsWith('  no-store-deletes:\n'));
    assert.match(job ?? '', /^ {8}run: node \.github\/scripts\/check-no-store-deletes\.mjs$/m);
    assert.doesNotMatch(job, /^ {4}if:/m, 'the job has no condition');
});

test('tests, docs, the content folder and this check are not judged', () => {
    assert.equal(isJudged('.github/scripts/a.test.mjs'), false);
    assert.equal(isJudged('docs/plan/x.md'), false);
    assert.equal(isJudged('content/dino/x/book.json'), false);
    assert.equal(isJudged('.github/scripts/check-no-store-deletes.mjs'), false);
    assert.equal(isJudged('worker-configuration.d.ts'), false);
    assert.equal(isJudged('image.png'), false);
    assert.equal(isJudged('.github/scripts/publish-store-books.mjs'), true);
    assert.equal(isJudged('tools/dino/upload-store-story.ps1'), true);
    assert.equal(isJudged('.github/workflows/dino-store.yml'), true);
});
