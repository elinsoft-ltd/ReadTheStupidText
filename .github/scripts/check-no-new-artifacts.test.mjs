import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, writeFileSync, rmSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';

import { addedArtifactUploads } from './check-no-new-artifacts.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const script = join(here, 'check-no-new-artifacts.mjs');

const diffAdding = (line) => [
    'diff --git a/.github/workflows/x.yml b/.github/workflows/x.yml',
    '--- a/.github/workflows/x.yml',
    '+++ b/.github/workflows/x.yml',
    '@@ -10,0 +11,3 @@ jobs:',
    `+${line}`,
    '+        with:',
    '+          name: trace',
].join('\n');

test('a diff adding actions/upload-artifact is refused, with the file named', () => {
    const found = addedArtifactUploads(diffAdding('      - uses: actions/upload-artifact@v4'));
    assert.equal(found.length, 1);
    assert.equal(found[0].file, '.github/workflows/x.yml');
});

test('the CLI exits 1 on such a diff file and 0 on one that adds none', () => {
    const dir = mkdtempSync(join(tmpdir(), 'no-artifacts-'));
    try {
        const bad = join(dir, 'bad.diff');
        const good = join(dir, 'good.diff');
        writeFileSync(bad, diffAdding('      - uses: actions/upload-artifact@v4'));
        writeFileSync(good, diffAdding('      - uses: actions/checkout@v4'));
        const run = (f) => spawnSync(process.execPath, [script, '--diff-file', f], { encoding: 'utf8' });
        const refused = run(bad);
        assert.equal(refused.status, 1);
        assert.match(refused.stdout, /x\.yml: adds - uses: actions\/upload-artifact@v4/);
        assert.equal(run(good).status, 0);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('review #6: upload-artifact/merge@ is refused; a version bump of an existing line is not, a second added one is', () => {
    assert.equal(addedArtifactUploads(diffAdding('      - uses: actions/upload-artifact/merge@v4')).length, 1);
    const bump = '--- a/w.yml\n+++ b/w.yml\n-      - uses: actions/upload-artifact@v3\n+      - uses: actions/upload-artifact@v4';
    assert.deepEqual(addedArtifactUploads(bump), []);
    assert.equal(addedArtifactUploads(`${bump}\n+      - uses: actions/upload-artifact@v4`).length, 1);
});

test('a comment, a removed line and a download-artifact use are not additions', () => {
    assert.deepEqual(addedArtifactUploads(diffAdding('      # no actions/upload-artifact here')), []);
    assert.deepEqual(addedArtifactUploads(diffAdding('      - uses: actions/download-artifact@v4')), []);
    assert.deepEqual(addedArtifactUploads('--- a/w.yml\n+++ b/w.yml\n-      - uses: actions/upload-artifact@v4'), []);
});

test('release-scripts.yml runs the check on pull requests with the full history (Slice 636 review #2)', () => {
    const workflow = readFileSync(join(here, '..', 'workflows', 'release-scripts.yml'), 'utf8');
    assert.match(workflow, /check-no-new-artifacts\.mjs --base "origin\/\$\{\{ github\.base_ref \}\}"/);
    assert.match(workflow, /fetch-depth: 0/);
    assert.match(workflow, /if: github\.event_name == 'pull_request'\r?\n\s+run: node \.github\/scripts\/check-no-new-artifacts\.mjs/);
});
