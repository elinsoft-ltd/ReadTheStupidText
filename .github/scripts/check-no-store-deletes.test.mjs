// Run: node --test .github/scripts/check-no-store-deletes.test.mjs (Slice 806 B4)
import test from 'node:test';
import assert from 'node:assert/strict';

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
