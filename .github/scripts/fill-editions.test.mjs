// Run: node --test .github/scripts/fill-editions.test.mjs (Slice 806 A6). The fill is read-only unless given --apply; nothing here touches a bucket.
import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

import { applyFill, editionOfListItem, packReadBy, planFill, reportLines, unreadableCopies } from './fill-editions.mjs';

const A = 'a'.repeat(32);
const SCRIPT = fileURLToPath(new URL('./fill-editions.mjs', import.meta.url));
const LIST = {
  stories: [{
    id: A, title: 'Moon Fox', version: 3, schemaVersion: 1, access: 'paid', bytes: 100,
    audio: { en: { version: 2, bytes: 5, url: '/x', 'Schema-version': 4, 'Compatibility-Schema-Versions': [2, 3] }, fa: { version: 1, bytes: 6, url: '/y' } },
    previewUrl: '/p', previewAudio: { en: { version: 2, url: '/q' } },
  }],
};

test('the edition of a live list item has the versions, reader fields and preview, and no links', () => {
  const edition = editionOfListItem(LIST.stories[0]);
  assert.equal(edition.version, 3);
  assert.deepEqual(edition.audio.en, { version: 2, bytes: 5, 'Schema-version': 4, 'Compatibility-Schema-Versions': [2, 3] });
  assert.deepEqual(edition.preview, { version: 3, audio: { en: 2 } });
});

test('every book, language and schema with no readable copy is listed', () => {
  const [{ edition }] = planFill(LIST);
  assert.deepEqual(unreadableCopies(A, edition, [1, 2, 3, 4]), [
    { book: A, language: 'en', schema: 1 },
    { book: A, language: 'fa', schema: 2 }, { book: A, language: 'fa', schema: 3 }, { book: A, language: 'fa', schema: 4 },
  ]);
  assert.equal(packReadBy({ version: 1 }, 1), true);
  const lines = reportLines(planFill(LIST), false);
  assert.equal(lines.filter((line) => line.startsWith('no readable copy')).length, 4);
  assert.match(lines.at(-1), /Dry run: nothing was written\./);
});

test('without --apply nothing is written: the put is never called and no file is made', () => {
  const folder = mkdtempSync(join(tmpdir(), 'fill-test-'));
  try {
    const puts = [];
    assert.deepEqual(applyFill(planFill(LIST), { apply: false, put: (upload) => puts.push(upload), folder }), []);
    assert.deepEqual(applyFill(planFill(LIST), { apply: undefined, put: (upload) => puts.push(upload), folder }), []);
    assert.deepEqual(puts, []);
    assert.equal(existsSync(join(folder, `edition-${A.length}.json`)) || puts.length > 0, false);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test('with --apply each book gets one new edition file, sent once', () => {
  const folder = mkdtempSync(join(tmpdir(), 'fill-test-'));
  try {
    const puts = [];
    const keys = applyFill(planFill(LIST), { apply: true, put: (upload) => puts.push(upload.key), now: () => '2027-01-02T03:04:05Z', folder });
    assert.deepEqual(keys, [`dinoreader/stories/${A}/edition-20270102T030405Z.json`]);
    assert.deepEqual(puts, keys);
    assert.equal(JSON.parse(readFileSync(join(folder, 'edition-20270102T030405Z.json'), 'utf8')).version, 3);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test('the command without --apply prints the plan, needs no token and exits 0', () => {
  const folder = mkdtempSync(join(tmpdir(), 'fill-test-'));
  try {
    const file = join(folder, 'list.json');
    writeFileSync(file, JSON.stringify(LIST));
    const env = { ...process.env, CLOUDFLARE_API_TOKEN: '', CLOUDFLARE_ACCOUNT_ID: '' };
    const run = spawnSync(process.execPath, [SCRIPT, '--live-file', file], { encoding: 'utf8', env });
    assert.equal(run.status, 0, run.stderr);
    assert.match(run.stdout, /would write a+: version 3/);
    assert.match(run.stdout, /no readable copy: book a+ language fa schema 2/);
    assert.match(run.stdout, /Dry run: nothing was written/);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test('nothing in the repo passes --apply to it: no workflow, no package.json script', () => {
  const root = fileURLToPath(new URL('../..', import.meta.url));
  const workflows = ['dino-store.yml', 'release-dino.yml'];
  const texts = [join(root, 'package.json'), ...workflows.map((name) => join(root, '.github', 'workflows', name))].map((path) => readFileSync(path, 'utf8'));
  for (const text of texts) assert.doesNotMatch(text, /fill-editions[^\n]*--apply/);
});
